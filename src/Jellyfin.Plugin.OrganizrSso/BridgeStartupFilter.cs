using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Jellyfin.Plugin.OrganizrSso;

/// <summary>
/// Puts <see cref="BridgeMiddleware"/> in front of the rest of Jellyfin's pipeline, so it sees the
/// web client's index.html before compression and can serve the bridge script.
/// </summary>
public class BridgeStartupFilter : IStartupFilter
{
    /// <inheritdoc />
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.UseMiddleware<BridgeMiddleware>();
            next(app);
        };
    }
}
