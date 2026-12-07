using Jellyfin.Data.Enums;
using Jellyfin.Plugin.AlbumBadges.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.AlbumBadges.Services;

/// <summary>
/// Applies the badge rules to the music albums (as Jellyfin tags) and builds the data the web
/// client script needs.
/// </summary>
public class BadgeService
{
    private static readonly TimeSpan _dataTtl = TimeSpan.FromMinutes(2);

    private readonly ILibraryManager _libraryManager;
    private readonly FileTagReader _tagReader;
    private readonly ILogger<BadgeService> _logger;
    private readonly SemaphoreSlim _applyLock = new(1, 1);
    private readonly object _dataLock = new();
    private BadgeData? _data;
    private DateTime _dataBuilt;

    public BadgeService(ILibraryManager libraryManager, FileTagReader tagReader, ILogger<BadgeService> logger)
    {
        _libraryManager = libraryManager;
        _tagReader = tagReader;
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
    /// Adds the tag of every folder / file tag rule to the albums that match it and removes it from
    /// the albums that no longer match. Returns the number of albums changed.
    /// </summary>
    public Task<int> ApplyAsync(IProgress<double>? progress, CancellationToken cancellationToken)
        => ApplyAsync(null, progress, cancellationToken);

    /// <summary>Same as <see cref="ApplyAsync(IProgress{double}?, CancellationToken)"/> for some albums only.</summary>
    public async Task<int> ApplyAsync(IReadOnlyCollection<Guid>? albumIds, IProgress<double>? progress, CancellationToken cancellationToken)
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

            var albums = albumIds is null
                ? GetAlbums()
                : albumIds.Select(id => _libraryManager.GetItemById(id)).OfType<MusicAlbum>().Cast<BaseItem>().ToList();
            var changed = 0;
            for (var i = 0; i < albums.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var album = albums[i];
                var wanted = rules.Where(r => Matches(r, album)).Select(r => r.EffectiveTag)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var current = album.Tags ?? [];
                var updated = current.Where(t => !managed.Contains(t)).Concat(wanted).ToArray();
                if (!SameTags(current, updated))
                {
                    album.Tags = updated;
                    await album.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                    changed++;
                }

                progress?.Report(100.0 * (i + 1) / albums.Count);
            }

            if (albumIds is null && !config.ManagedTags.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(ruleTags))
            {
                config.ManagedTags = ruleTags.ToList();
                plugin.SaveConfiguration();
            }

            if (albumIds is null || changed > 0)
            {
                _logger.LogInformation("Album badges applied to {Count} albums ({Changed} changed)", albums.Count, changed);
                Invalidate();
            }

            return changed;
        }
        finally
        {
            _applyLock.Release();
        }
    }

    /// <summary>Badges of every album that has at least one, plus the settings for the web client.</summary>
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
        var albums = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var libraries = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        if (rules.Count > 0)
        {
            var tagged = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = [BaseItemKind.MusicAlbum],
                Recursive = true,
                Tags = rules.Select(r => r.EffectiveTag).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            });

            foreach (var album in tagged)
            {
                var tags = (album.Tags ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var ids = rules.Where(r => tags.Contains(r.EffectiveTag)).Select(r => r.Id).ToList();
                if (ids.Count == 0)
                {
                    continue;
                }

                albums[album.Id.ToString("N")] = ids;
                foreach (var library in _libraryManager.GetCollectionFolders(album))
                {
                    var key = library.Id.ToString("N");
                    if (!libraries.TryGetValue(key, out var set))
                    {
                        libraries[key] = set = new HashSet<string>(StringComparer.Ordinal);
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
            Rules = rules.Select(r => new BadgeRuleInfo { Id = r.Id, Label = r.Label, Color = r.Color, Tag = r.EffectiveTag }).ToList(),
            Albums = albums,
            Libraries = libraries.ToDictionary(p => p.Key, p => rules.Where(r => p.Value.Contains(r.Id)).Select(r => r.Id).ToList())
        };

        lock (_dataLock)
        {
            _data = data;
            _dataBuilt = DateTime.UtcNow;
        }

        return data;
    }

    private IReadOnlyList<BaseItem> GetAlbums()
    {
        return _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.MusicAlbum],
            Recursive = true
        });
    }

    private static bool IsComplete(BadgeRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.Label) || string.IsNullOrWhiteSpace(rule.EffectiveTag))
        {
            return false;
        }

        return rule.Source switch
        {
            BadgeSource.Folder => !string.IsNullOrWhiteSpace(rule.FolderPath),
            BadgeSource.FileTag => !string.IsNullOrWhiteSpace(rule.FileTagName) && !string.IsNullOrWhiteSpace(rule.FileTagValue),
            _ => true
        };
    }

    private bool Matches(BadgeRule rule, BaseItem album)
    {
        return rule.Source switch
        {
            BadgeSource.Folder => GetPaths(album).Any(p => IsBelow(p, rule.FolderPath)),
            BadgeSource.FileTag => FirstTrackPath(album) is { } path
                && _tagReader.Read(path, rule.FileTagName.Trim()).Any(v => ValueMatches(v, rule)),
            _ => false
        };
    }

    private static bool ValueMatches(string value, BadgeRule rule)
    {
        var expected = rule.FileTagValue.Trim();
        return rule.ExactMatch
            ? string.Equals(value, expected, StringComparison.OrdinalIgnoreCase)
            : value.Contains(expected, StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> GetPaths(BaseItem album)
    {
        if (!string.IsNullOrEmpty(album.Path))
        {
            yield return album.Path;
        }

        if (album is MusicAlbum musicAlbum)
        {
            foreach (var track in musicAlbum.Tracks)
            {
                if (!string.IsNullOrEmpty(track.Path))
                {
                    yield return track.Path;
                }
            }
        }
    }

    private static string? FirstTrackPath(BaseItem album)
    {
        return album is MusicAlbum musicAlbum
            ? musicAlbum.Tracks.Select(t => t.Path).FirstOrDefault(p => !string.IsNullOrEmpty(p))
            : null;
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
}

public class BadgeData
{
    public bool ShowOnCards { get; set; }

    public bool ShowOnDetails { get; set; }

    public bool ShowFilterBar { get; set; }

    public string BadgePosition { get; set; } = "top-left";

    public List<BadgeRuleInfo> Rules { get; set; } = [];

    /// <summary>Album id (N format) → ids of its badge rules.</summary>
    public Dictionary<string, List<string>> Albums { get; set; } = [];

    /// <summary>Library id (N format) → ids of the badge rules that appear in it.</summary>
    public Dictionary<string, List<string>> Libraries { get; set; } = [];
}
