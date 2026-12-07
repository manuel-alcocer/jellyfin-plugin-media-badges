using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using AudioItem = MediaBrowser.Controller.Entities.Audio.Audio;

namespace Jellyfin.Plugin.MediaBadges.Services;

/// <summary>
/// Applies the badges to items that are added or updated outside of a full library scan (for
/// example when a single album or film is refreshed), and to their album, season and series, so a
/// badge does not disappear until the next scan.
/// </summary>
public sealed class ItemWatcher : IHostedService, IDisposable
{
    private static readonly TimeSpan _delay = TimeSpan.FromSeconds(10);

    private readonly ILibraryManager _libraryManager;
    private readonly BadgeService _badges;
    private readonly ILogger<ItemWatcher> _logger;
    private readonly HashSet<Guid> _pending = [];
    private readonly object _lock = new();
    private Timer? _timer;

    public ItemWatcher(ILibraryManager libraryManager, BadgeService badges, ILogger<ItemWatcher> logger)
    {
        _libraryManager = libraryManager;
        _badges = badges;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new Timer(_ => Flush(), null, Timeout.Infinite, Timeout.Infinite);
        _libraryManager.ItemAdded += OnItemChanged;
        _libraryManager.ItemUpdated += OnItemChanged;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded -= OnItemChanged;
        _libraryManager.ItemUpdated -= OnItemChanged;
        _timer?.Change(Timeout.Infinite, Timeout.Infinite);
        return Task.CompletedTask;
    }

    public void Dispose() => _timer?.Dispose();

    private static IEnumerable<Guid> Affected(BaseItem item)
    {
        if (BadgeService.SupportedTypes.ContainsKey(item.GetBaseItemKind().ToString()))
        {
            yield return item.Id;
        }

        switch (item)
        {
            case AudioItem { AlbumEntity: { } album }:
                yield return album.Id;
                break;
            case Episode episode:
                if (episode.SeasonId != Guid.Empty)
                {
                    yield return episode.SeasonId;
                }

                if (episode.SeriesId != Guid.Empty)
                {
                    yield return episode.SeriesId;
                }

                break;
            case Season season when season.SeriesId != Guid.Empty:
                yield return season.SeriesId;
                break;
            case Photo { ParentId: var parentId } when parentId != Guid.Empty:
                yield return parentId;
                break;
        }
    }

    private void OnItemChanged(object? sender, ItemChangeEventArgs e)
    {
        var ids = Affected(e.Item).ToList();
        if (ids.Count == 0)
        {
            return;
        }

        lock (_lock)
        {
            _pending.UnionWith(ids);
            _timer?.Change(_delay, Timeout.InfiniteTimeSpan);
        }
    }

    private void Flush()
    {
        List<Guid> ids;
        lock (_lock)
        {
            ids = _pending.ToList();
            _pending.Clear();
        }

        if (ids.Count == 0)
        {
            return;
        }

        // Items that already carry the right tags are not saved again, so this does not loop.
        _ = Task.Run(async () =>
        {
            try
            {
                await _badges.ApplyAsync(ids, null, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not apply media badges to {Count} changed items", ids.Count);
            }
        });
    }
}
