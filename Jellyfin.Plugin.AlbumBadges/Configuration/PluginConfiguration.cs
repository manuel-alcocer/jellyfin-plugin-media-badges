using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.AlbumBadges.Configuration;

/// <summary>
/// Where a badge rule takes its information from.
/// </summary>
public enum BadgeSource
{
    /// <summary>Albums stored below a folder.</summary>
    Folder = 0,

    /// <summary>Albums whose audio files carry a tag with a given value (for example MEDIA=Vinyl).</summary>
    FileTag = 1,

    /// <summary>Albums that already have a Jellyfin tag (set by hand or by another tool).</summary>
    JellyfinTag = 2
}

/// <summary>
/// One badge: which albums get it and how it looks.
/// </summary>
public class BadgeRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public bool Enabled { get; set; } = true;

    /// <summary>Text shown on the badge.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Badge background colour (CSS colour).</summary>
    public string Color { get; set; } = "#00a4dc";

    public BadgeSource Source { get; set; } = BadgeSource.Folder;

    /// <summary>Folder for <see cref="BadgeSource.Folder"/> rules.</summary>
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>Audio file tag (field) name for <see cref="BadgeSource.FileTag"/> rules.</summary>
    public string FileTagName { get; set; } = "MEDIA";

    /// <summary>Value the file tag must have for <see cref="BadgeSource.FileTag"/> rules.</summary>
    public string FileTagValue { get; set; } = string.Empty;

    /// <summary>When false, the file tag only has to contain the value.</summary>
    public bool ExactMatch { get; set; } = true;

    /// <summary>
    /// Jellyfin tag the rule is based on. For <see cref="BadgeSource.JellyfinTag"/> rules it is read;
    /// for the other sources the plugin adds it to the matching albums. Empty means "use the label".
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
