using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.OrganizrSso;

/// <summary>
/// Serves the HomePort SSO bridge script and adds it to the top of the web client's index.html.
/// Nothing is written to disk, so it works with read-only web folders and survives upgrades.
/// </summary>
public class BridgeMiddleware
{
    private const string ScriptName = "organizr-sso-bridge.js";
    private const string ScriptTag = "<script src=\"" + ScriptName + "\"></script>";

    private static readonly Lazy<byte[]> _script = new(LoadScript);

    private readonly RequestDelegate _next;
    private readonly ILogger<BridgeMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BridgeMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="logger">The logger.</param>
    public BridgeMiddleware(RequestDelegate next, ILogger<BridgeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Handles a request.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        if (path.EndsWith("/web/" + ScriptName, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.ContentType = "application/javascript; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.ContentLength = _script.Value.Length;
            if (HttpMethods.IsGet(context.Request.Method))
            {
                await context.Response.Body.WriteAsync(_script.Value).ConfigureAwait(false);
            }

            return;
        }

        if (!IsIndexPage(path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        // Ask for an uncompressed page so the HTML can be edited, then restore the real body stream
        context.Request.Headers.AcceptEncoding = "identity";
        context.Request.Headers.IfNoneMatch = string.Empty;
        context.Request.Headers.IfModifiedSince = string.Empty;
        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await _next(context).ConfigureAwait(false);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        var bytes = buffer.ToArray();
        var contentType = context.Response.ContentType ?? string.Empty;
        if (context.Response.StatusCode == StatusCodes.Status200OK
            && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrEmpty(context.Response.Headers.ContentEncoding))
        {
            var html = Encoding.UTF8.GetString(bytes);
            var injected = Inject(html);
            if (injected is null)
            {
                _logger.LogWarning("HomePort SSO: could not find <head> in the web client page, serving it unchanged");
            }
            else
            {
                bytes = Encoding.UTF8.GetBytes(injected);
                context.Response.Headers.ETag = string.Empty;
                context.Response.Headers.LastModified = string.Empty;
                context.Response.Headers.CacheControl = "no-cache";
            }
        }

        context.Response.ContentLength = bytes.Length;
        if (HttpMethods.IsGet(context.Request.Method))
        {
            await originalBody.WriteAsync(bytes).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Adds the bridge script tag right after the opening head tag.
    /// </summary>
    /// <param name="html">The page.</param>
    /// <returns>The page with the script tag, or null when there's no head tag.</returns>
    public static string? Inject(string html)
    {
        if (html.Contains(ScriptTag, StringComparison.Ordinal))
        {
            return html;
        }

        var start = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
        var end = start < 0 ? -1 : html.IndexOf('>', start);
        return end < 0 ? null : html.Insert(end + 1, ScriptTag);
    }

    private static bool IsIndexPage(string path)
    {
        return path.EndsWith("/web", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/web/", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] LoadScript()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptName)
            ?? throw new InvalidOperationException(ScriptName + " is missing from the plugin");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
