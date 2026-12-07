using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.AlbumBadges.Services;

/// <summary>
/// Applies the badges to albums (and the albums of songs) that are added or updated outside of a
/// full library scan, for example when a single album is refreshed, so the badge does not disappear
/// until the next scan.
/// </summary>
public sealed class AlbumWatcher : IHostedService, IDisposable
{
    private static readonly TimeSpan _delay = TimeSpan.FromSeconds(10);

    private readonly ILibraryManager _libraryManager;
    private readonly BadgeService _badges;
    private readonly ILogger<AlbumWatcher> _logger;
    private readonly HashSet<Guid> _pending = [];
    private readonly object _lock = new();
    private Timer? _timer;

    public AlbumWatcher(ILibraryManager libraryManager, BadgeService badges, ILogger<AlbumWatcher> logger)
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

    private void OnItemChanged(object? sender, ItemChangeEventArgs e)
    {
        var albumId = e.Item switch
        {
            MusicAlbum album => album.Id,
            Audio audio when audio.AlbumEntity is { } album => album.Id,
            _ => Guid.Empty
        };
        if (albumId == Guid.Empty)
        {
            return;
        }

        lock (_lock)
        {
            _pending.Add(albumId);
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

        // Albums that already carry the right tags are not saved again, so this does not loop.
        _ = Task.Run(async () =>
        {
            try
            {
                await _badges.ApplyAsync(ids, null, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not apply album badges to {Count} changed albums", ids.Count);
            }
        });
    }
}
