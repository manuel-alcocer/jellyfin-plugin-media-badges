using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TagLib;

namespace Jellyfin.Plugin.AlbumBadges.Services;

/// <summary>
/// Reads free-form tags (Vorbis comments, ID3v2 TXXX, MP4 freeform atoms, APE items) from audio
/// files. Results are cached per file and modification time.
/// </summary>
public class FileTagReader
{
    // ID3v2 frames that store fields written by MusicBrainz Picard under a different name.
    private static readonly Dictionary<string, string> _id3Frames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MEDIA"] = "TMED",
        ["LABEL"] = "TPUB"
    };

    private readonly ConcurrentDictionary<string, (DateTime Modified, Dictionary<string, string[]> Fields)> _cache =
        new(StringComparer.Ordinal);

    private readonly ILogger<FileTagReader> _logger;

    public FileTagReader(ILogger<FileTagReader> logger)
    {
        _logger = logger;
    }

    /// <summary>Values of <paramref name="field"/> in the file; empty when missing or unreadable.</summary>
    public string[] Read(string path, string field)
    {
        DateTime modified;
        try
        {
            modified = System.IO.File.GetLastWriteTimeUtc(path);
        }
        catch (Exception)
        {
            return [];
        }

        if (!_cache.TryGetValue(path, out var entry) || entry.Modified != modified)
        {
            entry = (modified, new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase));
            _cache[path] = entry;
        }

        lock (entry.Fields)
        {
            if (!entry.Fields.TryGetValue(field, out var values))
            {
                values = ReadFromFile(path, field);
                entry.Fields[field] = values;
            }

            return values;
        }
    }

    private string[] ReadFromFile(string path, string field)
    {
        try
        {
            using var file = TagLib.File.Create(new TagLib.File.LocalFileAbstraction(path), ReadStyle.None);
            var values = new List<string>();

            if (file.GetTag(TagTypes.Xiph) is TagLib.Ogg.XiphComment xiph)
            {
                values.AddRange(xiph.GetField(field.ToUpperInvariant()));
            }

            if (file.GetTag(TagTypes.FlacMetadata) is TagLib.Flac.Metadata flac
                && flac.GetComment(false, null) is TagLib.Ogg.XiphComment flacXiph)
            {
                values.AddRange(flacXiph.GetField(field.ToUpperInvariant()));
            }

            if (file.GetTag(TagTypes.Id3v2) is TagLib.Id3v2.Tag id3)
            {
                values.AddRange(id3.GetFrames<TagLib.Id3v2.UserTextInformationFrame>()
                    .Where(f => string.Equals(f.Description, field, StringComparison.OrdinalIgnoreCase))
                    .SelectMany(f => f.Text));
                if (_id3Frames.TryGetValue(field, out var frameId))
                {
                    values.AddRange(id3.GetFrames<TagLib.Id3v2.TextInformationFrame>(frameId).SelectMany(f => f.Text));
                }
            }

            if (file.GetTag(TagTypes.Apple) is TagLib.Mpeg4.AppleTag apple)
            {
                var value = apple.GetDashBox("com.apple.iTunes", field) ?? apple.GetDashBox("com.apple.iTunes", field.ToUpperInvariant());
                if (!string.IsNullOrEmpty(value))
                {
                    values.Add(value);
                }
            }

            if (file.GetTag(TagTypes.Ape) is TagLib.Ape.Tag ape && ape.GetItem(field) is { } item)
            {
                values.AddRange(item.ToStringArray());
            }

            return values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not read tags from {Path}", path);
            return [];
        }
    }
}
