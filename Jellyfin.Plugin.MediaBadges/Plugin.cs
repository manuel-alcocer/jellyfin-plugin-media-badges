using Jellyfin.Plugin.MediaBadges.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.MediaBadges;

/// <summary>
/// Shows configurable badges (CD, Vinyl, 4K, HDR...) on albums, movies, series and photos in the
/// web client and lets you filter a library by them.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer, IServerConfigurationManager serverConfiguration)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
        if (EnsureDefaults(Configuration, serverConfiguration.Configuration.UICulture))
        {
            SaveConfiguration();
        }
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Media Badges";

    public override Guid Id => Guid.Parse("b7e3d2a1-5c4f-4b8e-9d6a-3f2e1c0b9a84");

    public override string Description =>
        "Shows configurable badges (CD, Vinyl, 4K, HDR...) on albums, movies, series and photos and lets you filter a library by them.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configPage.html",
                EnableInMainMenu = true,
                DisplayName = "Media Badges",
                MenuIcon = "new_releases"
            }
        ];
    }

    private static bool EnsureDefaults(PluginConfiguration config, string? culture)
    {
        var changed = false;
        if (!config.Initialized)
        {
            // Default badge texts follow the server language (Dashboard → General → Preferred display language).
            var spanish = culture?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true;
            config.Rules.Add(new BadgeRule
            {
                Label = "CD", Color = "#1e88e5", ItemTypes = ["MusicAlbum"], Source = BadgeSource.FileTag,
                FileTagName = "MEDIA", FileTagValue = "CD", ExactMatch = false
            });
            config.Rules.Add(new BadgeRule
            {
                Label = spanish ? "Vinilo" : "Vinyl", Color = "#e53935", ItemTypes = ["MusicAlbum"], Source = BadgeSource.FileTag,
                FileTagName = "MEDIA", FileTagValue = "Vinyl", ExactMatch = false
            });
            config.Rules.Add(new BadgeRule
            {
                Label = "4K", Color = "#8e24aa", ItemTypes = ["Movie", "Series", "Episode"], Source = BadgeSource.MediaInfo,
                MediaProperty = MediaProperty.Resolution, MediaValue = "4K"
            });
            config.Rules.Add(new BadgeRule
            {
                Label = "HDR", Color = "#f9a825", ItemTypes = ["Movie", "Series", "Episode"], Source = BadgeSource.MediaInfo,
                MediaProperty = MediaProperty.VideoRange, MediaValue = "HDR"
            });
            config.Initialized = true;
            changed = true;
        }

        foreach (var rule in config.Rules)
        {
            // Older settings had no item kinds: they were album badges.
            var types = rule.ItemTypes.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (types.Count == 0)
            {
                types.Add("MusicAlbum");
            }

            if (types.Count != rule.ItemTypes.Count)
            {
                rule.ItemTypes = types;
                changed = true;
            }
        }

        return changed;
    }
}
