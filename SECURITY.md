# Security policy

## Supported versions

Only the latest release of Organizr SSO gets security fixes. If you're on an older version, update to the [latest release](https://github.com/joshlove007/jellyfin-plugin-organizr-sso/releases/latest) before reporting a problem.

## Reporting a vulnerability

Please don't open a public issue for security problems. Report them privately through GitHub's private vulnerability reporting instead:

https://github.com/joshlove007/jellyfin-plugin-organizr-sso/security/advisories/new

Include the Jellyfin version, the plugin version, and steps to reproduce if you can. I'll follow up in the advisory.

## Related project

This plugin pairs with [joshlove007/Organizr](https://github.com/joshlove007/Organizr), which sets the `jellyfin_credentials` cookie the plugin reads. If the problem is in how Organizr creates or shares that session, report it to the Organizr repository the same way.
