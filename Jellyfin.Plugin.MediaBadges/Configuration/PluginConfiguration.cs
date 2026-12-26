using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MediaBadges.Configuration;

/// <summary>
/// Where a badge rule takes its information from.
/// </summary>
public enum BadgeSource
{
    /// <summary>Items stored below a folder.</summary>
    Folder = 0,

    /// <summary>Music albums whose audio files carry a tag with a given value (for example MEDIA=Vinyl).</summary>
    FileTag = 1,

    /// <summary>Items that already have a Jellyfin tag (set by hand or by another tool).</summary>
    JellyfinTag = 2,

    /// <summary>Technical information Jellyfin already knows (resolution, HDR, codecs...).</summary>
    MediaInfo = 3,

    /// <summary>Items added to Jellyfin in the last days.</summary>
    DateAdded = 4,

    /// <summary>Items whose file took the place of a former one in the last days.</summary>
    Replaced = 5
}

/// <summary>
/// Technical property checked by <see cref="BadgeSource.MediaInfo"/> rules.
/// </summary>
public enum MediaProperty
{
    /// <summary>8K, 4K, 1080p, 720p or SD.</summary>
    Resolution = 0,

    /// <summary>SDR, HDR, HDR10, HDR10+, Dolby Vision, HLG.</summary>
    VideoRange = 1,

    /// <summary>Video codec and profile (hevc, h264, av1...).</summary>
    VideoCodec = 2,

    /// <summary>Audio codec, profile and channel layout of any audio track (TrueHD, Atmos, DTS, 5.1...).</summary>
    AudioFormat = 3,

    /// <summary>File container (mkv, mp4, flac...).</summary>
    Container = 4
}

/// <summary>
/// One badge: which items get it and how it looks.
/// </summary>
public class BadgeRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public bool Enabled { get; set; } = true;

    /// <summary>Draw the badge on covers and on the item page (false: only the filter button and the tag).</summary>
    public bool ShowBadge { get; set; } = true;

    /// <summary>Offer a filter button for the badge in the library views.</summary>
    public bool ShowFilter { get; set; } = true;

    /// <summary>Text shown on the badge.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Badge background colour (CSS colour).</summary>
    public string Color { get; set; } = "#00a4dc";

    /// <summary>
    /// Item kinds the badge applies to (MusicAlbum, Movie, Series, Season, Episode, Photo, PhotoAlbum).
    /// Starts empty: XmlSerializer appends to pre-filled lists.
    /// </summary>
    public List<string> ItemTypes { get; set; } = [];

    public BadgeSource Source { get; set; } = BadgeSource.Folder;

    /// <summary>Folder for <see cref="BadgeSource.Folder"/> rules.</summary>
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>Audio file tag (field) name for <see cref="BadgeSource.FileTag"/> rules.</summary>
    public string FileTagName { get; set; } = "MEDIA";

    /// <summary>Value the file tag must have for <see cref="BadgeSource.FileTag"/> rules.</summary>
    public string FileTagValue { get; set; } = string.Empty;

    /// <summary>Property checked by <see cref="BadgeSource.MediaInfo"/> rules.</summary>
    public MediaProperty MediaProperty { get; set; } = MediaProperty.Resolution;

    /// <summary>Value the property must have for <see cref="BadgeSource.MediaInfo"/> rules.</summary>
    public string MediaValue { get; set; } = string.Empty;

    /// <summary>Number of days for <see cref="BadgeSource.DateAdded"/> and <see cref="BadgeSource.Replaced"/> rules.</summary>
    public int Days { get; set; } = 30;

    /// <summary>When false, the file tag / media value only has to contain the expected value.</summary>
    public bool ExactMatch { get; set; } = true;

    /// <summary>
    /// For albums, series and seasons with <see cref="BadgeSource.MediaInfo"/> rules: every track or
    /// episode must match (true) or one is enough (false).
    /// </summary>
    public bool MatchAllChildren { get; set; }

    /// <summary>
    /// Jellyfin tag the rule is based on. For <see cref="BadgeSource.JellyfinTag"/> rules it is read;
    /// for the other sources the plugin adds it to the matching items. Empty means "use the label".
    /// </summary>
    public string JellyfinTag { get; set; } = string.Empty;

    public string EffectiveTag => string.IsNullOrWhiteSpace(JellyfinTag) ? Label.Trim() : JellyfinTag.Trim();
}

public class PluginConfiguration : BasePluginConfiguration
{
    // Lists start empty: XmlSerializer appends to pre-filled lists on every load.
    public List<BadgeRule> Rules { get; set; } = [];

    /// <summary>Tags the plugin has written, so they can be removed when a rule changes or is deleted.</summary>
    public List<string> ManagedTags { get; set; } = [];

    /// <summary>False until the default rules have been created once.</summary>
    public bool Initialized { get; set; }

    public bool ShowOnCards { get; set; } = true;

    public bool ShowOnDetails { get; set; } = true;

    public bool ShowFilterBar { get; set; } = true;

    /// <summary>top-left, top-right, bottom-left or bottom-right.</summary>
    public string BadgePosition { get; set; } = "top-left";
}
