using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Jellyfin.Plugin.AlbumBadges.Services;

/// <summary>
/// Puts <see cref="ScriptInjectionMiddleware"/> in front of the Jellyfin pipeline, so the web
/// client index.html can be changed in memory (the web folder is often read-only).
/// </summary>
public class ScriptInjectionStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseMiddleware<ScriptInjectionMiddleware>();
            next(app);
        };
    }
}

/// <summary>
/// Adds the Album Badges script to the web client index.html.
/// </summary>
public class ScriptInjectionMiddleware
{
    private const string Marker = "AlbumBadges/albumBadges.js";

    private readonly RequestDelegate _next;

    public ScriptInjectionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) || !IsWebIndex(context.Request.Path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        // Ask for the plain, full document so it can be edited.
        context.Request.Headers.Remove(HeaderNames.AcceptEncoding);
        context.Request.Headers.Remove(HeaderNames.IfNoneMatch);
        context.Request.Headers.Remove(HeaderNames.IfModifiedSince);

        var original = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await _next(context).ConfigureAwait(false);
        }
        finally
        {
            context.Response.Body = original;
        }

        buffer.Position = 0;
        var isHtml = context.Response.ContentType?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true;
        if (context.Response.StatusCode != StatusCodes.Status200OK || !isHtml)
        {
            await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false);
            return;
        }

        var html = Encoding.UTF8.GetString(buffer.ToArray());
        var bodyEnd = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        if (bodyEnd >= 0 && !html.Contains(Marker, StringComparison.Ordinal))
        {
            var version = typeof(ScriptInjectionMiddleware).Assembly.GetName().Version;
            html = html.Insert(bodyEnd, $"<script defer src=\"../{Marker}?v={version}\"></script>");
        }

        var bytes = Encoding.UTF8.GetBytes(html);
        context.Response.Headers.Remove(HeaderNames.ETag);
        context.Response.Headers.Remove(HeaderNames.LastModified);
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.ContentLength = bytes.Length;
        await original.WriteAsync(bytes, context.RequestAborted).ConfigureAwait(false);
    }

    private static bool IsWebIndex(PathString path)
    {
        var value = path.Value ?? string.Empty;
        return value.EndsWith("/web/", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase);
    }
}
