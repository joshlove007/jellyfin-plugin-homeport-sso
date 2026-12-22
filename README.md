# HomePort SSO for Jellyfin

A Jellyfin plugin that signs Jellyfin web in with the session [HomePort](https://github.com/joshlove007/HomePort) created, even when Jellyfin is on a different subdomain than the portal. It also works with [Organizr](https://github.com/joshlove007/Organizr).

> **Formerly Organizr SSO.** This plugin used to be called "Organizr SSO" and lived at `joshlove007/jellyfin-plugin-organizr-sso`. It is the same plugin with the same ID, so Jellyfin offers 1.1.0.0 and later as an update to an existing install. Nothing changes for Organizr users. If you added the old repository URL to Jellyfin, switch it to the new one below (see [Moving from Organizr SSO](#moving-from-organizr-sso)).

## How it works

When you sign in to HomePort (or Organizr) with Jellyfin SSO enabled, the portal sets a `jellyfin_credentials` cookie on your parent domain (for example `.example.com`). Jellyfin web, however, keeps its session in `localStorage`, which is per origin, so `jellyfin.example.com` can't see a session created from `homepage.example.com`.

This plugin bridges that gap:

- It serves a small script at `/web/organizr-sso-bridge.js`.
- It adds `<script src="organizr-sso-bridge.js" data-server-id="<this server's Id>"></script>` right after `<head>` in Jellyfin web's `index.html`.
- On page load, the script copies the `jellyfin_credentials` cookie into Jellyfin web's `localStorage`, so Jellyfin opens already signed in. It only does so when the cookie's server Id is this server's, so a second Jellyfin under the same parent domain never gets another server's session. The session is stored under the address Jellyfin web uses for this server: the page URL up to `/web`, including any base URL.

The page is changed in memory as it is served. The plugin doesn't write any files, so it works with read-only web directories (for example in Docker images).

The script, its storage keys and the DLL keep their original `organizr` names, so sessions and installs from Organizr SSO carry over unchanged.

## Requirements

- Jellyfin 10.11 or 12.
- HomePort or Organizr with Jellyfin SSO enabled.
- The portal and Jellyfin served from subdomains of the same parent domain (for example `homepage.example.com` and `jellyfin.example.com`), with the portal's cookie domain set to that parent domain.

## Install

### From HomePort

1. Set `HomePort__CookieDomain` to your parent domain (for example `.example.com`) and restart HomePort.
2. In HomePort, open **Admin > Single sign-on > Apps** (`/admin/sso/apps`) and fill in the Jellyfin card: turn on **Sign people in to Jellyfin when they sign in to HomePort**, set the **Jellyfin API URL**, the **Public Jellyfin URL** and an **API key**, then save.
3. In the **HomePort SSO plugin** box on the same card, choose **Install**. HomePort adds this repository to Jellyfin, installs the plugin and restarts Jellyfin unless someone is watching something. **Check** shows whether it's installed and which version.

The card's **Plugin repository** field holds the manifest URL HomePort adds to Jellyfin. It defaults to the URL below.

If Jellyfin's public address is behind HomePort's built-in gate, HomePort hands `jellyfin_credentials` to Jellyfin's host only, instead of putting it on the parent domain where every sibling app's scripts can read it. The plugin works the same either way. See HomePort's [single sign-on docs](https://github.com/joshlove007/HomePort/blob/main/docs/sso.md#jellyfins-cookie) for details.

### From Organizr

Organizr's Jellyfin SSO settings can add this repository, install the plugin, and restart Jellyfin for you in one click.

### From the plugin repository

1. In Jellyfin, open **Dashboard > Plugins > Repositories**.
2. Add a repository with any name (for example `HomePort SSO`) and this URL:

   ```
   https://raw.githubusercontent.com/joshlove007/jellyfin-plugin-homeport-sso/manifest/manifest.json
   ```

3. Open **Catalog**, select **HomePort SSO**, and install it.
4. Restart Jellyfin.

Jellyfin installs the build that matches your server version and offers updates from the same repository.

### Manual install

1. Download the zip that matches your Jellyfin version from the [latest release](https://github.com/joshlove007/jellyfin-plugin-homeport-sso/releases/latest):
   - `homeport-sso_<version>_jellyfin-10.11.zip` for Jellyfin 10.11
   - `homeport-sso_<version>_jellyfin-12.zip` for Jellyfin 12

   Releases before 1.1.0.0 named them `organizr-sso_<version>_jellyfin-<line>.zip`.
2. Extract `Jellyfin.Plugin.OrganizrSso.dll` into a new folder in Jellyfin's plugin directory, for example `<jellyfin config>/plugins/HomePort SSO_1.1.1.0/`. The plugin directory is `/config/plugins` in the official Docker image. If an older version sits in another folder (such as `Organizr SSO_1.0.0.0`), delete that folder first.
3. Restart Jellyfin.

## Moving from Organizr SSO

- **Repository URL.** In **Dashboard > Plugins > Repositories**, replace `https://raw.githubusercontent.com/joshlove007/jellyfin-plugin-organizr-sso/manifest/manifest.json` with the new URL above. GitHub redirects the old URL for now, but don't rely on it.
- **Update.** Jellyfin matches updates by the plugin's ID, which hasn't changed, so the update shows up under **Dashboard > Plugins** like any other. Restart Jellyfin afterwards.
- **Old folder.** Jellyfin names plugin folders `<Name>_<version>`, so the update goes into `HomePort SSO_<version>` (for example `HomePort SSO_1.1.1.0`) and Jellyfin marks `Organizr SSO_1.0.0.0` as superseded. It isn't loaded any more, but Jellyfin only cleans up old folders of a plugin with the same name, so it stays on disk. You can delete it once the new version is running.

## Verify

1. **Dashboard > Plugins** lists **HomePort SSO** as **Active**.
2. View the source of `https://jellyfin.example.com/web/`: it contains `<script src="organizr-sso-bridge.js" data-server-id="..."></script>` right after `<head>`, with the same Id as `https://jellyfin.example.com/System/Info/Public`.
3. `https://jellyfin.example.com/web/organizr-sso-bridge.js` returns the script.
4. Sign in to HomePort (or Organizr), then open Jellyfin in the same browser. You should be signed in without a login prompt.

## Uninstall

Open **Dashboard > Plugins**, select **HomePort SSO**, choose **Uninstall**, and restart Jellyfin. Because the plugin never changes files on disk, Jellyfin web goes back to normal as soon as the plugin is gone. If you installed from the repository, you can also remove it under **Dashboard > Plugins > Repositories**.

## Build

Requires the .NET 9 and .NET 10 SDKs.

```
dotnet build src/Jellyfin.Plugin.OrganizrSso/Jellyfin.Plugin.OrganizrSso.csproj -c Release -p:JellyfinLine=10.11
dotnet build src/Jellyfin.Plugin.OrganizrSso/Jellyfin.Plugin.OrganizrSso.csproj -c Release -p:JellyfinLine=12
```

`JellyfinLine=10.11` targets .NET 9 and Jellyfin 10.11, `JellyfinLine=12` targets .NET 10 and Jellyfin 12.

The project, namespace and DLL are still called `Jellyfin.Plugin.OrganizrSso`. Only the name Jellyfin shows changed, so an update replaces the same DLL and a manual upgrade can't end up with two copies of the plugin in one folder.

## Releases

Pushing a tag like `v1.1.0.0` builds both Jellyfin lines, publishes a GitHub release with one zip per line, and adds the new versions to `manifest.json` on the `manifest` branch, along with the plugin's current name and description. The message of an annotated tag becomes the changelog; [CHANGELOG.md](CHANGELOG.md) keeps the history.

## License

[GPL-3.0](LICENSE)
