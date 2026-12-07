using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.AlbumBadges.Services;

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

    public ApplyBadgesScheduledTask(BadgeService badges)
    {
        _badges = badges;
    }

    public string Name => "Apply album badges";

    public string Key => "AlbumBadgesApply";

    public string Description => "Adds the badge tags to the music albums that match the Album Badges rules.";

    public string Category => "Album Badges";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        => _badges.ApplyAsync(progress, cancellationToken);

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() => [];
}
