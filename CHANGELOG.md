# Changelog

## Unreleased

- Fixed: a session that 1.1.0.0 handed over kept its old `RemoteAddress`, because the bridge leaves a session it already handed over to this address alone (so a manual sign-out sticks). It now points just that address at this host when the stored entry still has this server's Id and the handed-over token, then reloads once if Jellyfin web had already started. Signing in to the portal again fixed it too.

## 1.1.1.0 (2026-12-22)

- Fixed: when the bridge hands the session to an entry Jellyfin web last reached through its `RemoteAddress`, it now points that address at this host too, not only `ManualAddress` and `LocalAddress`. Before, Jellyfin web could keep using an old remote address, for example the portal's Jellyfin URL or a host name Jellyfin no longer sits behind, because it opens a saved server at the address of the mode it last connected with and also retries that address when it reconnects.

## 1.1.0.0

Renamed from Organizr SSO to HomePort SSO.

- Jellyfin now shows the plugin as **HomePort SSO**. It is the same plugin with the same ID, so it installs as an update to Organizr SSO 1.0.0.0.
- The repository moved to `joshlove007/jellyfin-plugin-homeport-sso`. The new manifest URL is `https://raw.githubusercontent.com/joshlove007/jellyfin-plugin-homeport-sso/manifest/manifest.json`.
- Release zips are now called `homeport-sso_<version>_jellyfin-<line>.zip`. The DLL inside is still `Jellyfin.Plugin.OrganizrSso.dll`.
- Still works with Organizr. How the plugin reads the `jellyfin_credentials` cookie hasn't changed.
- After updating, Jellyfin leaves the old `Organizr SSO_1.0.0.0` folder on disk, marked as superseded. You can delete it.
- Fixed, on Jellyfin 10.11: opening Jellyfin under a different address than the portal's Jellyfin URL (another host name, for example through HomePort's gate, or a base URL such as `https://example.com/jellyfin`) left you on Jellyfin's login page. The bridge stored the session under the portal's URL; Jellyfin web looks servers up by its own address for the page (the URL up to `/web`, ignoring case), didn't find that entry, and replaced the list with one for the page's address and no token in the same page load. Because the bridge remembered the token as handed over, it never tried again. The bridge now hands the session to this server's stored entry (found by its Id, else by the page's address), moves it to the front of the list and sets its `ManualAddress` and `LocalAddress` to the page's server address, so whichever entry and address Jellyfin web picks lead to this host. Other entries with this server's Id, such as one an older version left at the portal's URL, are removed. On the first load after updating, a session handed over by an older version is applied once more (once per browser tab) if this address has no session yet; if it already has one, it is left alone.
- Fixed, on Jellyfin 12: Jellyfin web 12 looks servers up and replaces the list in the same way, so the same problem and the same fixes (page address including the base URL, and the one retry after updating) apply there too.
- Fixed, on both lines: the session in the cookie is only applied on the Jellyfin it was made for. The plugin now puts this server's Id on the script tag (`data-server-id`, no inline script, so a Content Security Policy is unaffected), and the bridge ignores a cookie for another server Id. Before, a second Jellyfin under the same parent domain with the plugin installed could pick up the first server's token and lose its own sign-ins. If `index.html` already loads the bridge the plugin serves from a tag added by hand (its `src`, resolved against the page, has the same scheme, host and path as `organizr-sso-bridge.js` next to the page), the plugin adds the Id to that tag instead of adding a second one. A tag that loads some other copy (another scheme, host, base URL or folder) and a tag inside an HTML comment are left alone, and the plugin adds its own tag as well. Without an Id the bridge applies nothing and logs one warning in the browser console.
- The bridge now remembers what it handed over as the token plus the address (`organizr_sso_token` holds JSON). Signing out of Jellyfin by hand is respected when that token and address match; signing out of the portal still removes the handed-over session.

## 1.0.0.0

Initial release.

Signs Jellyfin web in with your Organizr session, including when Jellyfin is on a different subdomain. Builds for Jellyfin 10.11 and 12.
