using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MediaBadges.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;
using AudioItem = MediaBrowser.Controller.Entities.Audio.Audio;

namespace Jellyfin.Plugin.MediaBadges.Services;

/// <summary>
/// Applies the badge rules to the library items (as Jellyfin tags) and builds the data the web
/// client script needs.
/// </summary>
public class BadgeService
{
    /// <summary>Item kinds a badge can be put on.</summary>
    public static readonly IReadOnlyDictionary<string, BaseItemKind> SupportedTypes =
        new Dictionary<string, BaseItemKind>(StringComparer.OrdinalIgnoreCase)
        {
            ["MusicAlbum"] = BaseItemKind.MusicAlbum,
            ["Movie"] = BaseItemKind.Movie,
            ["Series"] = BaseItemKind.Series,
            ["Season"] = BaseItemKind.Season,
            ["Episode"] = BaseItemKind.Episode,
            ["MusicVideo"] = BaseItemKind.MusicVideo,
            ["Video"] = BaseItemKind.Video,
            ["Photo"] = BaseItemKind.Photo,
            ["PhotoAlbum"] = BaseItemKind.PhotoAlbum
        };

    private static readonly TimeSpan _dataTtl = TimeSpan.FromMinutes(2);

    private readonly ILibraryManager _libraryManager;
    private readonly FileTagReader _tagReader;
    private readonly FileHistory _history;
    private readonly ILogger<BadgeService> _logger;
    private readonly SemaphoreSlim _applyLock = new(1, 1);
    private readonly object _dataLock = new();
    private BadgeData? _data;
    private DateTime _dataBuilt;

    public BadgeService(ILibraryManager libraryManager, FileTagReader tagReader, FileHistory history, ILogger<BadgeService> logger)
    {
        _libraryManager = libraryManager;
        _tagReader = tagReader;
        _history = history;
        _logger = logger;
        if (Plugin.Instance is { } plugin)
        {
            plugin.ConfigurationChanged += (_, _) => Invalidate();
        }
    }

    public void Invalidate()
    {
        lock (_dataLock)
        {
            _data = null;
        }
    }

    /// <summary>
    /// Adds the tag of every folder / file tag / media info rule to the items that match it and
    /// removes it from the items that no longer match. Returns the number of items changed.
    /// </summary>
    public Task<int> ApplyAsync(IProgress<double>? progress, CancellationToken cancellationToken)
        => ApplyAsync(null, progress, cancellationToken);

    /// <summary>Same as <see cref="ApplyAsync(IProgress{double}?, CancellationToken)"/> for some items only.</summary>
    public async Task<int> ApplyAsync(IReadOnlyCollection<Guid>? itemIds, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        await _applyLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var plugin = Plugin.Instance!;
            var config = plugin.Configuration;
            var rules = config.Rules
                .Where(r => r.Enabled && r.Source != BadgeSource.JellyfinTag && IsComplete(r))
                .ToList();
            var ruleTags = rules.Select(r => r.EffectiveTag).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var managed = new HashSet<string>(ruleTags, StringComparer.OrdinalIgnoreCase);
            managed.UnionWith(config.ManagedTags);

            // Tags of "Jellyfin tag" rules are never touched, even if a former rule wrote them.
            foreach (var rule in config.Rules.Where(r => r.Source == BadgeSource.JellyfinTag))
            {
                managed.Remove(rule.EffectiveTag);
            }

            var items = itemIds is null ? GetCandidates(rules, managed) : GetItems(itemIds);
            var replacedRules = rules.Where(r => r.Source == BadgeSource.Replaced).ToList();
            var replacedKinds = replacedRules.SelectMany(r => r.ItemTypes).ToHashSet(StringComparer.OrdinalIgnoreCase);
            UpdateHistory(replacedRules, itemIds is null ? null : items);

            var changed = 0;
            for (var i = 0; i < items.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var item = items[i];
                var kind = item.GetBaseItemKind().ToString();
                var wanted = rules
                    .Where(r => r.ItemTypes.Contains(kind, StringComparer.OrdinalIgnoreCase) && Matches(r, item, replacedKinds.Contains(kind)))
                    .Select(r => r.EffectiveTag)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var current = item.Tags ?? [];
                var updated = current.Where(t => !managed.Contains(t)).Concat(wanted).ToArray();
                if (!SameTags(current, updated))
                {
                    item.Tags = updated;
                    await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                    changed++;
                }

                progress?.Report(100.0 * (i + 1) / items.Count);
            }

            if (itemIds is null && !config.ManagedTags.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(ruleTags))
            {
                config.ManagedTags = ruleTags.ToList();
                plugin.SaveConfiguration();
            }

            if (itemIds is null || changed > 0)
            {
                _logger.LogInformation("Media badges applied to {Count} items ({Changed} changed)", items.Count, changed);
                Invalidate();
            }

            return changed;
        }
        finally
        {
            _applyLock.Release();
        }
    }

    /// <summary>Badges of every item that has at least one, plus the settings for the web client.</summary>
    public BadgeData GetData()
    {
        lock (_dataLock)
        {
            if (_data is not null && DateTime.UtcNow - _dataBuilt < _dataTtl)
            {
                return _data;
            }
        }

        var config = Plugin.Instance!.Configuration;
        var rules = config.Rules.Where(r => r.Enabled && IsComplete(r)).ToList();
        var items = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var libraries = new Dictionary<string, Dictionary<string, HashSet<string>>>(StringComparer.Ordinal);

        if (rules.Count > 0)
        {
            var tagged = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = KindsOf(rules),
                Recursive = true,
                Tags = rules.Select(r => r.EffectiveTag).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            });

            foreach (var item in tagged)
            {
                var kind = item.GetBaseItemKind().ToString();
                var tags = (item.Tags ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var ids = rules
                    .Where(r => r.ItemTypes.Contains(kind, StringComparer.OrdinalIgnoreCase) && tags.Contains(r.EffectiveTag))
                    .Select(r => r.Id)
                    .ToList();
                if (ids.Count == 0)
                {
                    continue;
                }

                items[item.Id.ToString("N")] = ids;
                foreach (var library in _libraryManager.GetCollectionFolders(item))
                {
                    var key = library.Id.ToString("N");
                    if (!libraries.TryGetValue(key, out var byKind))
                    {
                        libraries[key] = byKind = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
                    }

                    if (!byKind.TryGetValue(kind, out var set))
                    {
                        byKind[kind] = set = new HashSet<string>(StringComparer.Ordinal);
                    }

                    set.UnionWith(ids);
                }
            }
        }

        var data = new BadgeData
        {
            ShowOnCards = config.ShowOnCards,
            ShowOnDetails = config.ShowOnDetails,
            ShowFilterBar = config.ShowFilterBar,
            BadgePosition = config.BadgePosition,
            Rules = rules.Select(r => new BadgeRuleInfo
            {
                Id = r.Id, Label = r.Label, Color = r.Color, Tag = r.EffectiveTag, ShowBadge = r.ShowBadge, ShowFilter = r.ShowFilter
            }).ToList(),
            Items = items,
            Libraries = libraries.ToDictionary(
                p => p.Key,
                p => p.Value.ToDictionary(k => k.Key, k => rules.Where(r => k.Value.Contains(r.Id)).Select(r => r.Id).ToList()))
        };

        lock (_dataLock)
        {
            _data = data;
            _dataBuilt = DateTime.UtcNow;
        }

        return data;
    }

    /// <summary>Records the files of the changed items, or of the whole server when null.</summary>
    private void UpdateHistory(List<BadgeRule> replacedRules, List<BaseItem>? changed)
    {
        var kinds = FileHistory.LeafKinds(KindsOf(replacedRules));
        if (kinds.Length == 0)
        {
            return;
        }

        var leaves = changed is null
            ? _libraryManager.GetItemList(new InternalItemsQuery { IncludeItemTypes = kinds, Recursive = true })
            : changed.SelectMany(FileHistory.Leaves);
        _history.Update(leaves, kinds, changed is null, DateTime.UtcNow);
    }

    /// <summary>Items of the rules' kinds plus any item still carrying a managed tag.</summary>
    private List<BaseItem> GetCandidates(List<BadgeRule> rules, HashSet<string> managed)
    {
        var result = new Dictionary<Guid, BaseItem>();
        var kinds = KindsOf(rules);
        if (kinds.Length > 0)
        {
            foreach (var item in _libraryManager.GetItemList(new InternalItemsQuery { IncludeItemTypes = kinds, Recursive = true }))
            {
                result[item.Id] = item;
            }
        }

        if (managed.Count > 0)
        {
            var stale = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = SupportedTypes.Values.ToArray(),
                Recursive = true,
                Tags = managed.ToArray()
            });
            foreach (var item in stale)
            {
                result.TryAdd(item.Id, item);
            }
        }

        return result.Values.ToList();
    }

    private List<BaseItem> GetItems(IEnumerable<Guid> ids)
    {
        return ids.Select(id => _libraryManager.GetItemById(id))
            .OfType<BaseItem>()
            .Where(i => SupportedTypes.ContainsKey(i.GetBaseItemKind().ToString()))
            .ToList();
    }

    private static BaseItemKind[] KindsOf(IEnumerable<BadgeRule> rules)
    {
        return rules.SelectMany(r => r.ItemTypes)
            .Where(t => SupportedTypes.ContainsKey(t))
            .Select(t => SupportedTypes[t])
            .Distinct()
            .ToArray();
    }

    private static bool IsComplete(BadgeRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Label) || string.IsNullOrWhiteSpace(rule.EffectiveTag) || rule.ItemTypes.Count == 0)
        {
            return false;
        }

        return rule.Source switch
        {
            BadgeSource.Folder => !string.IsNullOrWhiteSpace(rule.FolderPath),
            BadgeSource.FileTag => !string.IsNullOrWhiteSpace(rule.FileTagName) && !string.IsNullOrWhiteSpace(rule.FileTagValue),
            BadgeSource.MediaInfo => !string.IsNullOrWhiteSpace(rule.MediaValue),
            BadgeSource.DateAdded or BadgeSource.Replaced => rule.Days > 0,
            _ => true
        };
    }

    private bool Matches(BadgeRule rule, BaseItem item, bool hasReplacedBadge)
    {
        return rule.Source switch
        {
            BadgeSource.Folder => GetPaths(item).Any(p => IsBelow(p, rule.FolderPath)),
            BadgeSource.FileTag => FirstTrackPath(item) is { } path
                && _tagReader.Read(path, rule.FileTagName.Trim()).Any(v => ValueMatches(v, rule.FileTagValue, rule.ExactMatch)),
            BadgeSource.MediaInfo => MatchesMediaInfo(rule, item),
            BadgeSource.DateAdded => MatchesDateAdded(rule, item, hasReplacedBadge),
            BadgeSource.Replaced => MatchesReplaced(rule, item),
            _ => false
        };
    }

    private static bool MatchesMediaInfo(BadgeRule rule, BaseItem item)
    {
        bool Leaf(BaseItem leaf) => MediaInfoReader.Values(leaf, rule.MediaProperty)
            .Any(v => ValueMatches(v, rule.MediaValue, rule.ExactMatch));

        if (item is not Folder folder)
        {
            return Leaf(item);
        }

        // Albums, series and seasons: look at their tracks / episodes.
        var leaves = folder.GetRecursiveChildren(i => i is Video || i is AudioItem);
        if (leaves.Count == 0)
        {
            return false;
        }

        return rule.MatchAllChildren ? leaves.All(Leaf) : leaves.Any(Leaf);
    }

    private bool MatchesReplaced(BadgeRule rule, BaseItem item)
    {
        var since = DateTime.UtcNow.AddDays(-rule.Days);
        return FileHistory.Leaves(item).Any(l => _history.IsReplacementSince(l, since));
    }

    private bool MatchesDateAdded(BadgeRule rule, BaseItem item, bool hasReplacedBadge)
    {
        var since = DateTime.UtcNow.AddDays(-rule.Days);
        if (hasReplacedBadge)
        {
            // Files that replace a former one have their own badge: they do not make the title new.
            var leaves = FileHistory.Leaves(item).ToList();
            if (leaves.Any(_history.IsReplacement))
            {
                return leaves.Any(l => l.DateCreated >= since && !_history.IsReplacement(l));
            }
        }

        if (item.DateCreated >= since)
        {
            return true;
        }

        // Albums, series and seasons: also new when a track or episode was added recently.
        return item is Folder folder
            && folder.GetRecursiveChildren(i => (i is Video || i is AudioItem) && i.DateCreated >= since).Count > 0;
    }

    private static bool ValueMatches(string value, string expected, bool exact)
    {
        expected = expected.Trim();
        return exact
            ? string.Equals(value, expected, StringComparison.OrdinalIgnoreCase)
            : value.Contains(expected, StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> GetPaths(BaseItem item)
    {
        if (!string.IsNullOrEmpty(item.Path))
        {
            yield return item.Path;
        }

        // Albums built from tags can span several folders.
        if (item is MusicAlbum album)
        {
            foreach (var track in album.Tracks)
            {
                if (!string.IsNullOrEmpty(track.Path))
                {
                    yield return track.Path;
                }
            }
        }
    }

    private static string? FirstTrackPath(BaseItem item)
    {
        return item switch
        {
            MusicAlbum album => album.Tracks.Select(t => t.Path).FirstOrDefault(p => !string.IsNullOrEmpty(p)),
            AudioItem audio => audio.Path,
            _ => null
        };
    }

    private static bool IsBelow(string path, string folder)
    {
        var root = folder.Trim().TrimEnd('/', '\\');
        if (root.Length == 0)
        {
            return false;
        }

        return path.Equals(root, StringComparison.Ordinal)
            || path.StartsWith(root + "/", StringComparison.Ordinal)
            || path.StartsWith(root + "\\", StringComparison.Ordinal);
    }

    private static bool SameTags(string[] a, string[] b)
    {
        return a.Length == b.Length && a.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b);
    }
}

public class BadgeRuleInfo
{
    public string Id { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public string Tag { get; set; } = string.Empty;

    public bool ShowBadge { get; set; } = true;

    public bool ShowFilter { get; set; } = true;
}

public class BadgeData
{
    public bool ShowOnCards { get; set; }

    public bool ShowOnDetails { get; set; }

    public bool ShowFilterBar { get; set; }

    public string BadgePosition { get; set; } = "top-left";

    public List<BadgeRuleInfo> Rules { get; set; } = [];

    /// <summary>Item id (N format) → ids of its badge rules.</summary>
    public Dictionary<string, List<string>> Items { get; set; } = [];

    /// <summary>Library id (N format) → item kind → ids of the badge rules that appear in it.</summary>
    public Dictionary<string, Dictionary<string, List<string>>> Libraries { get; set; } = [];
}
