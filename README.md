# Organizr SSO for Jellyfin

A Jellyfin plugin that signs Jellyfin web in with the session [Organizr](https://github.com/joshlove007/Organizr) created, even when Jellyfin is on a different subdomain than Organizr.

## How it works

When you sign in to Organizr with Jellyfin SSO enabled, Organizr sets a `jellyfin_credentials` cookie on your parent domain (for example `.example.com`). Jellyfin web, however, keeps its session in `localStorage`, which is per origin, so `jellyfin.example.com` can't see a session created from `organizr.example.com`.

This plugin bridges that gap:

- It serves a small script at `/web/organizr-sso-bridge.js`.
- It adds `<script src="organizr-sso-bridge.js"></script>` right after `<head>` in Jellyfin web's `index.html`.
- On page load, the script copies the `jellyfin_credentials` cookie into Jellyfin web's `localStorage`, so Jellyfin opens already signed in.

The page is changed in memory as it is served. The plugin doesn't write any files, so it works with read-only web directories (for example in Docker images).

## Requirements

- Jellyfin 10.11 or 12.
- Organizr with Jellyfin SSO enabled.
- Organizr and Jellyfin served from subdomains of the same parent domain (for example `organizr.example.com` and `jellyfin.example.com`), with Organizr's cookie domain set to that parent domain.

## Install

### From the plugin repository (recommended)

1. In Jellyfin, open **Dashboard > Plugins > Repositories**.
2. Add a repository with any name (for example `Organizr SSO`) and this URL:

   ```
   https://raw.githubusercontent.com/joshlove007/jellyfin-plugin-organizr-sso/manifest/manifest.json
   ```

3. Open **Catalog**, select **Organizr SSO**, and install it.
4. Restart Jellyfin.

Jellyfin installs the build that matches your server version and offers updates from the same repository.

### From Organizr

Organizr's Jellyfin SSO settings can add this repository, install the plugin, and restart Jellyfin for you in one click.

### Manual install

1. Download the zip that matches your Jellyfin version from the [latest release](https://github.com/joshlove007/jellyfin-plugin-organizr-sso/releases/latest):
   - `organizr-sso_<version>_jellyfin-10.11.zip` for Jellyfin 10.11
   - `organizr-sso_<version>_jellyfin-12.zip` for Jellyfin 12
2. Extract `Jellyfin.Plugin.OrganizrSso.dll` into a new folder in Jellyfin's plugin directory, for example `<jellyfin config>/plugins/Organizr SSO_1.0.0.0/`. The plugin directory is `/config/plugins` in the official Docker image.
3. Restart Jellyfin.

## Verify

1. **Dashboard > Plugins** lists **Organizr SSO** as **Active**.
2. View the source of `https://jellyfin.example.com/web/`: it contains `<script src="organizr-sso-bridge.js"></script>` right after `<head>`.
3. `https://jellyfin.example.com/web/organizr-sso-bridge.js` returns the script.
4. Sign in to Organizr, then open Jellyfin in the same browser. You should be signed in without a login prompt.

## Uninstall

Open **Dashboard > Plugins**, select **Organizr SSO**, choose **Uninstall**, and restart Jellyfin. Because the plugin never changes files on disk, Jellyfin web goes back to normal as soon as the plugin is gone. If you installed from the repository, you can also remove it under **Dashboard > Plugins > Repositories**.

## Build

Requires the .NET 9 and .NET 10 SDKs.

```
dotnet build src/Jellyfin.Plugin.OrganizrSso/Jellyfin.Plugin.OrganizrSso.csproj -c Release -p:JellyfinLine=10.11
dotnet build src/Jellyfin.Plugin.OrganizrSso/Jellyfin.Plugin.OrganizrSso.csproj -c Release -p:JellyfinLine=12
```

`JellyfinLine=10.11` targets .NET 9 and Jellyfin 10.11, `JellyfinLine=12` targets .NET 10 and Jellyfin 12.

## Releases

Pushing a tag like `v1.0.0.0` builds both Jellyfin lines, publishes a GitHub release with one zip per line, and adds the new versions to `manifest.json` on the `manifest` branch. The message of an annotated tag becomes the changelog.

## License

[GPL-3.0](LICENSE)
