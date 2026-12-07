using System.Net.Mime;
using Jellyfin.Plugin.MediaBadges.Services;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.MediaBadges.Api;

[ApiController]
[Route("MediaBadges")]
public class MediaBadgesController : ControllerBase
{
    private readonly BadgeService _badges;

    public MediaBadgesController(BadgeService badges)
    {
        _badges = badges;
    }

    /// <summary>The web client script (loaded before login, so anonymous).</summary>
    [HttpGet("mediaBadges.js")]
    [AllowAnonymous]
    public ActionResult GetScript()
    {
        var stream = typeof(Plugin).Assembly.GetManifestResourceStream($"{typeof(Plugin).Namespace}.Web.mediaBadges.js");
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=3600";
        return File(stream, "application/javascript; charset=utf-8");
    }

    /// <summary>Settings and badges for the web client.</summary>
    [HttpGet("Data")]
    [Authorize]
    [Produces(MediaTypeNames.Application.Json)]
    public ActionResult<BadgeData> GetData() => _badges.GetData();

    /// <summary>Applies the rules now.</summary>
    [HttpPost("Apply")]
    [Authorize(Policy = Policies.RequiresElevation)]
    [Produces(MediaTypeNames.Application.Json)]
    public async Task<ActionResult> Apply(CancellationToken cancellationToken)
    {
        var changed = await _badges.ApplyAsync(null, cancellationToken).ConfigureAwait(false);
        return Ok(new { Changed = changed });
    }
}
