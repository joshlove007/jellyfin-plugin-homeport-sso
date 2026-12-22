# Changelog

## 1.1.0.0

Renamed from Organizr SSO to HomePort SSO.

- Jellyfin now shows the plugin as **HomePort SSO**. It is the same plugin with the same ID, so it installs as an update to Organizr SSO 1.0.0.0.
- The repository moved to `joshlove007/jellyfin-plugin-homeport-sso`. The new manifest URL is `https://raw.githubusercontent.com/joshlove007/jellyfin-plugin-homeport-sso/manifest/manifest.json`.
- Release zips are now called `homeport-sso_<version>_jellyfin-<line>.zip`. The DLL inside is still `Jellyfin.Plugin.OrganizrSso.dll`.
- Still works with Organizr. How the plugin reads the `jellyfin_credentials` cookie hasn't changed.
- After updating, Jellyfin leaves the old `Organizr SSO_1.0.0.0` folder on disk, marked as superseded. You can delete it.

## 1.0.0.0

Initial release.

Signs Jellyfin web in with your Organizr session, including when Jellyfin is on a different subdomain. Builds for Jellyfin 10.11 and 12.
