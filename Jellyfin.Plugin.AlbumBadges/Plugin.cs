using Jellyfin.Plugin.AlbumBadges.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.AlbumBadges;

/// <summary>
/// Shows configurable badges (CD, Vinyl...) on music albums in the web client and lets you filter
/// a music library by them.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
        if (!Configuration.Initialized)
        {
            Configuration.Rules.Add(new BadgeRule
            {
                Label = "CD", Color = "#1e88e5", Source = BadgeSource.FileTag, FileTagName = "MEDIA", FileTagValue = "CD",
                ExactMatch = false
            });
            Configuration.Rules.Add(new BadgeRule
            {
                Label = "Vinyl", Color = "#e53935", Source = BadgeSource.FileTag, FileTagName = "MEDIA", FileTagValue = "Vinyl",
                ExactMatch = false
            });
            Configuration.Initialized = true;
            SaveConfiguration();
        }
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Album Badges";

    public override Guid Id => Guid.Parse("b7e3d2a1-5c4f-4b8e-9d6a-3f2e1c0b9a84");

    public override string Description =>
        "Shows configurable badges (CD, Vinyl...) on music albums and lets you filter a music library by them.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configPage.html",
                EnableInMainMenu = true,
                DisplayName = "Album Badges",
                MenuIcon = "album"
            }
        ];
    }
}
