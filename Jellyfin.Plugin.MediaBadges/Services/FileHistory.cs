using System.Globalization;
using System.Text.Json;
using Jellyfin.Data.Enums;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;
using AudioItem = MediaBrowser.Controller.Entities.Audio.Audio;

namespace Jellyfin.Plugin.MediaBadges.Services;

/// <summary>
/// Remembers which files each title (film, episode, track...) has had, so a file that takes the
/// place of a former one can be told from a title that is really new. Jellyfin forgets a title as
/// soon as its file is removed, so this cannot be worked out from the library alone.
/// Not thread safe: <see cref="BadgeService"/> uses it under its own lock.
/// </summary>
public class FileHistory
{
    /// <summary>A new file replaces a removed one only when it arrives within this time.</summary>
    private static readonly TimeSpan _replaceWindow = TimeSpan.FromDays(30);

    /// <summary>A file that changes this soon after it was first seen was still being copied.</summary>
    private static readonly TimeSpan _copyGrace = TimeSpan.FromHours(1);

    /// <summary>Smaller size changes are edits of the same file (tags, cover art...).</summary>
    private const double SizeTolerance = 0.01;

    private static readonly BaseItemKind[] _leafKinds =
        [BaseItemKind.Movie, BaseItemKind.Episode, BaseItemKind.MusicVideo, BaseItemKind.Video, BaseItemKind.Audio];

    private readonly string _file;
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<FileHistory> _logger;
    private readonly Dictionary<string, List<FileRecord>> _byTitle = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FileRecord> _byPath = new(StringComparer.Ordinal);
    private HashSet<string> _trackedKinds = [];
    private Dictionary<string, bool> _locations = [];
    private bool _loaded;
    private bool _dirty;

    public FileHistory(IApplicationPaths paths, ILibraryManager libraryManager, ILogger<FileHistory> logger)
    {
        _file = Path.Combine(paths.PluginConfigurationsPath, "Jellyfin.Plugin.MediaBadges.history.json");
        _libraryManager = libraryManager;
        _logger = logger;
    }

    /// <summary>Kinds of the items with a file of their own behind the kinds a badge applies to.</summary>
    public static BaseItemKind[] LeafKinds(IEnumerable<BaseItemKind> kinds)
    {
        return kinds.Select(k => k switch
            {
                BaseItemKind.MusicAlbum => BaseItemKind.Audio,
                BaseItemKind.Series or BaseItemKind.Season => BaseItemKind.Episode,
                _ => k
            })
            .Where(k => _leafKinds.Contains(k))
            .Distinct()
            .ToArray();
    }

    /// <summary>The item itself, or the tracks / episodes of an album, season or series.</summary>
    public static IEnumerable<BaseItem> Leaves(BaseItem item)
    {
        return item is Folder folder ? folder.GetRecursiveChildren(i => i is Video || i is AudioItem) : [item];
    }

    /// <summary>
    /// Records the current file of the given items. With <paramref name="complete"/> the items are
    /// every item of those kinds in the server, otherwise just some that changed.
    /// </summary>
    public void Update(IEnumerable<BaseItem> leaves, BaseItemKind[] kinds, bool complete, DateTime now)
    {
        Load();
        var names = kinds.Select(k => k.ToString()).ToHashSet(StringComparer.Ordinal);
        if (complete)
        {
            ForgetOtherKinds(names);
        }

        _locations = _libraryManager.GetVirtualFolders()
            .SelectMany(f => f.Locations ?? [])
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(l => l, IsOnline, StringComparer.Ordinal);

        foreach (var item in leaves.DistinctBy(i => i.Id))
        {
            var kind = item.GetBaseItemKind().ToString();
            if (names.Contains(kind) && !string.IsNullOrEmpty(item.Path) && !item.IsVirtualItem)
            {
                // Until every item of a kind has been seen once, unknown files are not new arrivals.
                Observe(item, kind + "|" + TitleOf(item), !_trackedKinds.Contains(kind), now);
            }
        }

        if (complete && !_trackedKinds.SetEquals(names))
        {
            _trackedKinds = names;
            _dirty = true;
        }

        // A complete pass always moves the "last seen" dates forward.
        if (_dirty || complete)
        {
            Save();
        }
    }

    /// <summary>True when the file of the item took the place of another one.</summary>
    public bool IsReplacement(BaseItem item) => Find(item) is { Replaced: true };

    /// <summary>True when the file of the item took the place of another one after the given date.</summary>
    public bool IsReplacementSince(BaseItem item, DateTime since) => Find(item) is { Replaced: true } record && record.FirstSeen >= since;

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    private static bool SizeDiffers(long a, long b) => a > 0 && b > 0 && Math.Abs(a - b) > SizeTolerance * Math.Max(a, b);

    /// <summary>False for an unmounted disk: its folder is missing or empty.</summary>
    private static bool IsOnline(string location)
    {
        try
        {
            return Directory.Exists(location) && Directory.EnumerateFileSystemEntries(location).Any();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string TitleOf(BaseItem item)
    {
        switch (item)
        {
            case Episode { IndexNumber: { } number } episode:
                var series = episode.Series is { } s ? ProviderOrName(s) : Normalize(episode.SeriesName);
                return string.Create(CultureInfo.InvariantCulture, $"{series}|s{episode.ParentIndexNumber}e{number}");
            case AudioItem audio:
                var artist = audio.AlbumArtists.Count > 0 ? audio.AlbumArtists[0] : audio.Artists.FirstOrDefault();
                var track = audio.IndexNumber is { } index
                    ? string.Create(CultureInfo.InvariantCulture, $"d{audio.ParentIndexNumber ?? 1}t{index}")
                    : Normalize(audio.Name);
                // Loose tracks without an album would otherwise share a title.
                return string.IsNullOrWhiteSpace(audio.Album)
                    ? $"{Normalize(artist)}||{Normalize(audio.Name)}"
                    : $"{Normalize(artist)}|{Normalize(audio.Album)}|{track}";
            default:
                return ProviderOrName(item);
        }
    }

    private static string ProviderOrName(BaseItem item)
    {
        foreach (var provider in new[] { MetadataProvider.Tmdb, MetadataProvider.Imdb, MetadataProvider.Tvdb })
        {
            if (item.GetProviderId(provider) is { Length: > 0 } id)
            {
                return $"{provider}:{id}";
            }
        }

        return string.Create(CultureInfo.InvariantCulture, $"{Normalize(item.Name)}|{item.ProductionYear}");
    }

    private static string Normalize(string? text) => (text ?? string.Empty).Trim().ToLowerInvariant();

    private FileRecord? Find(BaseItem item)
        => string.IsNullOrEmpty(item.Path) ? null : _byPath.GetValueOrDefault(item.Path);

    private void Observe(BaseItem item, string title, bool baseline, DateTime now)
    {
        var size = item.Size ?? 0;
        if (!_byTitle.TryGetValue(title, out var files))
        {
            _byTitle[title] = files = [];
        }

        if (_byPath.TryGetValue(item.Path, out var record))
        {
            if (record.Title != title)
            {
                // Identified (or identified again) since the last time.
                Remove(record);
                Add(record, title);
                files = _byTitle[title];
            }

            if (SizeDiffers(record.Size, size) && now - record.FirstSeen > _copyGrace)
            {
                record.FirstSeen = now;
                record.Replaced = true;
                _dirty = true;
            }
        }
        else if (size > 0 && files.Find(f => f.Size == size && !Exists(f.Path)) is { } moved)
        {
            // Same file, renamed or moved.
            _byPath.Remove(moved.Path);
            moved.Path = item.Path;
            _byPath[moved.Path] = record = moved;
            _dirty = true;
        }
        else
        {
            record = new FileRecord { Path = item.Path, FirstSeen = baseline ? item.DateCreated : now };
            Add(record, title);
        }

        if (size > 0 && record.Size != size)
        {
            record.Size = size;
            _dirty = true;
        }

        record.LastSeen = now;
        if (files.Count > 1)
        {
            SettleRemoved(files, now);
        }
    }

    /// <summary>Hands the place of the files that are gone over to the newest file of the title.</summary>
    private void SettleRemoved(List<FileRecord> files, DateTime now)
    {
        var gone = files.Where(f => f.LastSeen != now && IsGone(f.Path)).ToList();
        if (gone.Count == 0)
        {
            return;
        }

        var newest = files.Except(gone).MaxBy(f => f.FirstSeen);
        foreach (var old in gone)
        {
            var expired = now - old.LastSeen > _replaceWindow;
            var replaced = !expired && newest is not null && newest.FirstSeen > old.FirstSeen;
            if (replaced)
            {
                newest!.Replaced = true;
            }

            if (replaced || expired)
            {
                Remove(old);
            }
        }
    }

    /// <summary>The file was deleted, as opposed to being on a disk that is not mounted now.</summary>
    private bool IsGone(string path)
    {
        return !Exists(path)
            && _locations.Any(l => l.Value && path.StartsWith(l.Key.TrimEnd('/', '\\'), StringComparison.Ordinal));
    }

    private void Add(FileRecord record, string title)
    {
        record.Title = title;
        if (!_byTitle.TryGetValue(title, out var files))
        {
            _byTitle[title] = files = [];
        }

        files.Add(record);
        _byPath[record.Path] = record;
        _dirty = true;
    }

    private void Remove(FileRecord record)
    {
        _byPath.Remove(record.Path);
        if (_byTitle.TryGetValue(record.Title, out var files) && files.Remove(record) && files.Count == 0)
        {
            _byTitle.Remove(record.Title);
        }

        _dirty = true;
    }

    private void ForgetOtherKinds(HashSet<string> kinds)
    {
        foreach (var record in _byPath.Values.Where(r => !kinds.Contains(r.Title.Split('|')[0])).ToList())
        {
            Remove(record);
        }
    }

    private void Load()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        if (!File.Exists(_file))
        {
            return;
        }

        try
        {
            using var stream = File.OpenRead(_file);
            var data = JsonSerializer.Deserialize<HistoryData>(stream) ?? new HistoryData();
            foreach (var record in data.Files)
            {
                Add(record, record.Title);
            }

            _trackedKinds = data.TrackedKinds.ToHashSet(StringComparer.Ordinal);
            _dirty = false;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not read the file history {File}; starting a new one", _file);
        }
    }

    private void Save()
    {
        try
        {
            var temp = _file + ".tmp";
            using (var stream = File.Create(temp))
            {
                JsonSerializer.Serialize(stream, new HistoryData { TrackedKinds = _trackedKinds.ToList(), Files = _byPath.Values.ToList() });
            }

            File.Move(temp, _file, true);
            _dirty = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not save the file history {File}", _file);
        }
    }

    private sealed class HistoryData
    {
        public List<string> TrackedKinds { get; set; } = [];

        public List<FileRecord> Files { get; set; } = [];
    }

    private sealed class FileRecord
    {
        public string Title { get; set; } = string.Empty;

        public string Path { get; set; } = string.Empty;

        public long Size { get; set; }

        public DateTime FirstSeen { get; set; }

        public DateTime LastSeen { get; set; }

        /// <summary>The file took the place of another one of the same title.</summary>
        public bool Replaced { get; set; }
    }
}
