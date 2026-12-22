using System;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.OrganizrSso;

/// <summary>
/// Signs Jellyfin web in with the session HomePort (or Organizr) created, so Jellyfin can live on its
/// own subdomain next to the portal.
/// </summary>
public class Plugin : BasePlugin<BasePluginConfiguration>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    /// <param name="applicationPaths">Application paths.</param>
    /// <param name="xmlSerializer">XML serializer.</param>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
    }

    /// <inheritdoc />
    public override string Name => "HomePort SSO";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("00f007bb-3e0e-4c7b-a3b1-b7f1dd19e0c0");

    /// <inheritdoc />
    public override string Description => "Signs Jellyfin web in with the session HomePort created, including when Jellyfin is on a different subdomain. Also works with Organizr.";
}
