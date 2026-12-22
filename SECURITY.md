# Security policy

## Supported versions

Only the latest release of HomePort SSO (formerly Organizr SSO) gets security fixes. If you're on an older version, update to the [latest release](https://github.com/joshlove007/jellyfin-plugin-homeport-sso/releases/latest) before reporting a problem.

## Reporting a vulnerability

Please don't open a public issue for security problems. Report them privately through GitHub's private vulnerability reporting instead:

https://github.com/joshlove007/jellyfin-plugin-homeport-sso/security/advisories/new

Include the Jellyfin version, the plugin version, which portal you use (HomePort or Organizr), and steps to reproduce if you can. I'll follow up in the advisory.

## Related projects

This plugin reads the `jellyfin_credentials` cookie that [joshlove007/HomePort](https://github.com/joshlove007/HomePort) or [joshlove007/Organizr](https://github.com/joshlove007/Organizr) sets. If the problem is in how the portal creates or shares that session, report it to that portal's repository the same way.
