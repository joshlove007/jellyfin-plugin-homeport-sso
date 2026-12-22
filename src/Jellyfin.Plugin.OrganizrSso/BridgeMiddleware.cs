using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MediaBrowser.Controller;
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
    private const string ScriptSource = "src=\"" + ScriptName + "\"";

    private static readonly Regex _scriptTag = new(
        @"<script\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _srcAttribute = new(
        @"\ssrc\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s>]+))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private static readonly Lazy<byte[]> _script = new(LoadScript);

    private readonly RequestDelegate _next;
    private readonly IServerApplicationHost _host;
    private readonly ILogger<BridgeMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BridgeMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="host">The server, for its Id.</param>
    /// <param name="logger">The logger.</param>
    public BridgeMiddleware(RequestDelegate next, IServerApplicationHost host, ILogger<BridgeMiddleware> logger)
    {
        _next = next;
        _host = host;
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
            var injected = Inject(html, _host.SystemId, PageUri(context.Request));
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
    /// Adds the bridge script tag right after the opening head tag. The tag carries this server's Id, so the
    /// script only applies a session that was made for this server. A tag already in the page that loads the
    /// copy this plugin serves (older instructions had people add it to index.html by hand) gets the Id added in
    /// place instead, so the script still runs once. Tags loading some other copy, from another host or another
    /// folder, are left alone and the plugin's own tag is added as well.
    /// </summary>
    /// <param name="html">The page.</param>
    /// <param name="serverId">This server's Id, as /System/Info/Public reports it.</param>
    /// <param name="page">The page's address, to resolve relative script addresses against.</param>
    /// <returns>The page with the script tag, or null when there's no head tag.</returns>
    public static string? Inject(string html, string serverId, Uri page)
    {
        var idAttribute = " data-server-id=\"" + WebUtility.HtmlEncode(serverId) + "\"";
        var found = false;
        html = _scriptTag.Replace(html, tag =>
        {
            if (!LoadsServedBridge(tag.Value, page))
            {
                return tag.Value;
            }

            found = true;
            return tag.Value.Contains("data-server-id=", StringComparison.OrdinalIgnoreCase)
                ? tag.Value
                : tag.Value.Insert("<script".Length, idAttribute);
        });
        if (found)
        {
            return html;
        }

        var start = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
        var end = start < 0 ? -1 : html.IndexOf('>', start);
        return end < 0 ? null : html.Insert(end + 1, "<script " + ScriptSource + idAttribute + "></script>");
    }

    /// <summary>
    /// Whether a script start tag loads the bridge this middleware serves: its src resolves, against the page, to
    /// the page's own host and a path ending in /web/organizr-sso-bridge.js.
    /// </summary>
    private static bool LoadsServedBridge(string tag, Uri page)
    {
        var src = _srcAttribute.Match(tag);
        if (!src.Success)
        {
            return false;
        }

        var value = WebUtility.HtmlDecode(src.Groups["value"].Value).Trim();
        return Uri.TryCreate(page, value, out var resolved)
            && string.Equals(resolved.Authority, page.Authority, StringComparison.OrdinalIgnoreCase)
            && resolved.AbsolutePath.EndsWith("/web/" + ScriptName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The page's address as the browser sees it, with a bare /web treated as the /web/ folder.
    /// </summary>
    private static Uri PageUri(HttpRequest request)
    {
        var path = request.PathBase.Value + request.Path.Value;
        if (path.EndsWith("/web", StringComparison.OrdinalIgnoreCase))
        {
            path += "/";
        }

        var host = request.Host.HasValue ? request.Host.Value : "localhost";
        return Uri.TryCreate(request.Scheme + "://" + host + path, UriKind.Absolute, out var page)
            ? page
            : new Uri("http://localhost/web/");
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
