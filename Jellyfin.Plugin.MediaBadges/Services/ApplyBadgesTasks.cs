using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.MediaBadges.Services;

/// <summary>Applies the badges after every library scan.</summary>
public class ApplyBadgesPostScanTask : ILibraryPostScanTask
{
    private readonly BadgeService _badges;

    public ApplyBadgesPostScanTask(BadgeService badges)
    {
        _badges = badges;
    }

    public Task Run(IProgress<double> progress, CancellationToken cancellationToken)
        => _badges.ApplyAsync(progress, cancellationToken);
}

/// <summary>Lets the admin apply the badges from Dashboard → Scheduled tasks.</summary>
public class ApplyBadgesScheduledTask : IScheduledTask
{
    private readonly BadgeService _badges;
    private readonly IServerConfigurationManager _serverConfiguration;

    public ApplyBadgesScheduledTask(BadgeService badges, IServerConfigurationManager serverConfiguration)
    {
        _badges = badges;
        _serverConfiguration = serverConfiguration;
    }

    // Jellyfin shows task names as given, so they follow the server language here.
    private bool Spanish => _serverConfiguration.Configuration.UICulture?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true;

    public string Name => Spanish ? "Aplicar distintivos" : "Apply media badges";

    public string Key => "MediaBadgesApply";

    public string Description => Spanish
        ? "Pone las etiquetas de los distintivos a los elementos que cumplen las reglas de Media Badges."
        : "Adds the badge tags to the items that match the Media Badges rules.";

    public string Category => "Media Badges";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        => _badges.ApplyAsync(progress, cancellationToken);

    /// <summary>Daily, so "date added" badges disappear when items stop being new.</summary>
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
    [
        new TaskTriggerInfo { Type = TaskTriggerInfoType.DailyTrigger, TimeOfDayTicks = TimeSpan.FromHours(4).Ticks }
    ];
}
