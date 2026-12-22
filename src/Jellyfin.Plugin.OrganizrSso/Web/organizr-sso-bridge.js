/*
 * HomePort (or Organizr) -> Jellyfin SSO bridge.
 *
 * The plugin serves this script and adds it to Jellyfin web's index.html. HomePort and Organizr
 * set a `jellyfin_credentials` cookie on the parent domain (e.g. .example.com) when you sign in,
 * but Jellyfin web reads its session from localStorage, which is per-origin. This copies
 * the cookie into Jellyfin's localStorage so jellyfin.example.com picks up the session
 * that homepage.example.com created.
 *
 * Load it as a plain (non-deferred) script at the top of <head> so it runs before the
 * Jellyfin bundles. If it runs later, it reloads the page once to apply the session.
 *
 * The storage keys below keep their original organizr_ names so existing sessions carry over.
 */
(function () {
	'use strict';
	var CREDENTIALS_KEY = 'jellyfin_credentials';
	var MARKER_KEY = 'organizr_sso_token';
	var RELOAD_FLAG = 'organizr_sso_reloaded';
	var REAPPLY_FLAG = 'organizr_sso_reapplied';

	function readCookie(name) {
		var match = document.cookie.match(new RegExp('(?:^|;\\s*)' + name + '=([^;]*)'));
		if (!match) {
			return null;
		}
		try {
			return decodeURIComponent(match[1]);
		} catch (e) {
			return null;
		}
	}

	function readJson(value) {
		try {
			return JSON.parse(value);
		} catch (e) {
			return null;
		}
	}

	function appStarted() {
		return typeof window.ApiClient !== 'undefined' || document.readyState === 'complete';
	}

	function reloadOnce() {
		if (appStarted() && !sessionStorage.getItem(RELOAD_FLAG)) {
			sessionStorage.setItem(RELOAD_FLAG, '1');
			window.location.reload();
		}
	}

	try {
		var stored = readJson(localStorage.getItem(CREDENTIALS_KEY)) || {};
		var servers = Array.isArray(stored.Servers) ? stored.Servers : [];
		var handedOver = localStorage.getItem(MARKER_KEY);
		var cookie = readJson(readCookie(CREDENTIALS_KEY));
		var incoming = cookie && Array.isArray(cookie.Servers) ? cookie.Servers[0] : null;

		if (!incoming || !incoming.AccessToken) {
			// Signed out of the portal: drop the session it handed over, keep manual Jellyfin logins.
			if (handedOver) {
				servers.forEach(function (server) {
					if (server.AccessToken === handedOver) {
						delete server.AccessToken;
						delete server.UserId;
					}
				});
				stored.Servers = servers;
				localStorage.setItem(CREDENTIALS_KEY, JSON.stringify(stored));
				localStorage.removeItem(MARKER_KEY);
			}
			return;
		}

		var target = null;
		servers.forEach(function (server) {
			if (server.Id === incoming.Id) {
				target = server;
			}
		});

		// Already applied; respect any manual sign-out or account switch since then. Storage can't tell a
		// manual sign-out from Jellyfin web dropping the token because the stored address isn't the host
		// this page is on (an older bridge saved the portal's Jellyfin URL, and Jellyfin may be opened
		// under another name, e.g. through a gate). So re-apply once per tab when this server has no
		// token and points somewhere else, and point it at this host.
		var reapply = false;
		if (handedOver === incoming.AccessToken) {
			reapply = target !== null
				&& !target.AccessToken
				&& target.ManualAddress !== window.location.origin
				&& sessionStorage.getItem(REAPPLY_FLAG) !== incoming.AccessToken;
			if (!reapply) {
				return;
			}
			sessionStorage.setItem(REAPPLY_FLAG, incoming.AccessToken);
		}

		if (!target) {
			// The credentials belong to this server (matched by Id), and the browser reached it here, so
			// use this origin rather than the portal's configured Jellyfin URL, which may be another host.
			target = { Id: incoming.Id, ManualAddress: window.location.origin };
			servers.unshift(target);
		}
		target.AccessToken = incoming.AccessToken;
		target.UserId = incoming.UserId;
		target.ManualAddress = reapply ? window.location.origin : (target.ManualAddress || window.location.origin);
		target.DateLastAccessed = Date.now();
		stored.Servers = servers;
		localStorage.setItem(CREDENTIALS_KEY, JSON.stringify(stored));
		localStorage.setItem(MARKER_KEY, incoming.AccessToken);
		reloadOnce();
	} catch (e) {
		if (window.console) {
			console.warn('HomePort SSO bridge:', e);
		}
	}
})();
