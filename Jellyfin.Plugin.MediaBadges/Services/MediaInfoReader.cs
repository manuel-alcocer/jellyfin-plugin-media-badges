using Jellyfin.Plugin.MediaBadges.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.MediaBadges.Services;

/// <summary>
/// Turns the media streams Jellyfin already stores for a video or audio item into the values a
/// <see cref="BadgeSource.MediaInfo"/> rule compares with.
/// </summary>
public static class MediaInfoReader
{
    public static IEnumerable<string> Values(BaseItem item, MediaProperty property)
    {
        if (property == MediaProperty.Container)
        {
            return string.IsNullOrEmpty(item.Container) ? [] : item.Container.Split(',', StringSplitOptions.TrimEntries);
        }

        var streams = item.GetMediaStreams();
        var video = streams.FirstOrDefault(s => s.Type == MediaStreamType.Video && !s.IsExternal && s.Width is > 0);
        return property switch
        {
            MediaProperty.Resolution => video is null ? [] : [Resolution(video.Width ?? 0, video.Height ?? 0)],
            MediaProperty.VideoRange => video is null ? [] : VideoRange(video),
            MediaProperty.VideoCodec => video is null ? [] : NonEmpty(video.Codec, video.Profile),
            MediaProperty.AudioFormat => streams.Where(s => s.Type == MediaStreamType.Audio)
                .SelectMany(s => NonEmpty(s.Codec, s.Profile, s.ChannelLayout, AudioName(s))),
            _ => []
        };
    }

    /// <summary>Resolution class; widths are checked first so cropped (wide) films keep their class.</summary>
    public static string Resolution(int width, int height)
    {
        if (width >= 6000 || height >= 3400)
        {
            return "8K";
        }

        if (width >= 3200 || height >= 1700)
        {
            return "4K";
        }

        if (width >= 1800 || height >= 1000)
        {
            return "1080p";
        }

        if (width >= 1200 || height >= 700)
        {
            return "720p";
        }

        return "SD";
    }

    private static IEnumerable<string> VideoRange(MediaStream video)
    {
        var range = video.VideoRange.ToString();
        var type = video.VideoRangeType.ToString();
        var values = new List<string> { range, type };
        if (type.StartsWith("DOVI", StringComparison.OrdinalIgnoreCase))
        {
            values.Add("Dolby Vision");
        }

        if (type.Contains("HDR10Plus", StringComparison.OrdinalIgnoreCase))
        {
            values.Add("HDR10+");
        }

        if (type.Contains("HDR10", StringComparison.OrdinalIgnoreCase))
        {
            values.Add("HDR10");
        }

        return values.Where(v => !string.IsNullOrEmpty(v) && v != "Unknown");
    }

    private static string? AudioName(MediaStream stream)
    {
        // Friendly names for the usual codecs, so a rule can say "DTS" or "Dolby Digital".
        return stream.Codec?.ToLowerInvariant() switch
        {
            "ac3" => "Dolby Digital",
            "eac3" => "Dolby Digital Plus",
            "truehd" => "Dolby TrueHD",
            "dts" => "DTS",
            _ => null
        };
    }

    private static IEnumerable<string> NonEmpty(params string?[] values)
        => values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim());
}
