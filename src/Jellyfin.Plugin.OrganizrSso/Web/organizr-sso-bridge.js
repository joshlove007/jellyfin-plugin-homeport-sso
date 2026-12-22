/*
 * HomePort (or Organizr) -> Jellyfin SSO bridge.
 *
 * The plugin serves this script and adds it to Jellyfin web's index.html, with this server's Id in
 * data-server-id. HomePort and Organizr set a `jellyfin_credentials` cookie on the parent domain
 * (e.g. .example.com) when you sign in, but Jellyfin web reads its session from localStorage, which
 * is per-origin. This copies the cookie into Jellyfin's localStorage so jellyfin.example.com picks
 * up the session that homepage.example.com created.
 *
 * Load it as a plain (non-deferred) script at the top of <head> so it runs before the
 * Jellyfin bundles. If it runs later, it reloads the page once to apply the session.
 *
 * The storage keys below keep their original organizr_ names so existing sessions carry over.
 */
(function () {
	'use strict';
	var CREDENTIALS_KEY = 'jellyfin_credentials';
	// What the bridge last handed over: {"token": ..., "address": ...}. Versions before 1.1.0.0 stored the bare token.
	var MARKER_KEY = 'organizr_sso_token';
	var RELOAD_FLAG = 'organizr_sso_reloaded';
	var REAPPLY_FLAG = 'organizr_sso_reapplied';

	// The plugin puts this server's Id on the bridge tag. Fall back to any tag carrying it, in case this copy was
	// loaded some other way.
	var script = document.currentScript;
	var serverId = script ? script.getAttribute('data-server-id') : null;
	if (!serverId) {
		var tagged = document.querySelector('script[data-server-id]');
		serverId = tagged ? tagged.getAttribute('data-server-id') : null;
	}
	// Without it no session is ever applied; say so once, even if the script is on the page twice.
	if (!serverId && window.console && !window.homePortSsoWarned) {
		window.homePortSsoWarned = true;
		console.warn('HomePort SSO bridge: no data-server-id on the script tag, so no session is applied. Is the HomePort SSO plugin installed and active?');
	}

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

	function readMarker() {
		var value = localStorage.getItem(MARKER_KEY);
		if (!value) {
			return null;
		}
		if (value.charAt(0) === '{') {
			var marker = readJson(value);
			if (marker && typeof marker.token === 'string') {
				return { token: marker.token, address: typeof marker.address === 'string' ? marker.address : null };
			}
		}
		return { token: value, address: null };
	}

	function sameText(a, b) {
		return typeof a === 'string' && typeof b === 'string' && a.toLowerCase() === b.toLowerCase();
	}

	function sameId(a, b) {
		return typeof a === 'string' && typeof b === 'string'
			&& a.replace(/-/g, '').toLowerCase() === b.replace(/-/g, '').toLowerCase();
	}

	// The address Jellyfin web gives this server: the page URL up to the last "/web", so it includes a base URL.
	function serverAddress() {
		var href = window.location.href;
		var index = href.toLowerCase().lastIndexOf('/web');
		return index !== -1 ? href.substring(0, index) : window.location.origin;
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
		var marker = readMarker();
		var cookie = readJson(readCookie(CREDENTIALS_KEY));
		var incoming = cookie && Array.isArray(cookie.Servers) ? cookie.Servers[0] : null;

		if (!incoming || !incoming.AccessToken) {
			// Signed out of the portal: drop the session it handed over, keep manual Jellyfin logins.
			if (marker) {
				servers.forEach(function (server) {
					if (server.AccessToken === marker.token) {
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

		// The cookie is shared by every Jellyfin under the cookie domain; only take the session made for this one.
		if (!sameId(incoming.Id, serverId)) {
			return;
		}

		var address = serverAddress();
		// Jellyfin web finds this server's stored entry by Id when it reconnects to known servers, and by address
		// (ignoring case) when it starts on this page. Hand over to the entry with this server's Id, else the one for
		// this address, and point all of its addresses here so whichever one Jellyfin web uses reaches this host.
		// The address comes from the page, never from the server: behind a reverse proxy Jellyfin sees the proxy's IP,
		// so the LocalAddress it reports (which Jellyfin web saves over ours) is often an internal one.
		var target = null;
		servers.forEach(function (server) {
			if (!target && sameId(server.Id, serverId)) {
				target = server;
			}
		});
		servers.forEach(function (server) {
			if (!target && (sameText(server.ManualAddress, address)
				|| sameText(server.LocalAddress, address)
				|| sameText(server.RemoteAddress, address))) {
				target = server;
			}
		});

		if (marker && marker.token === incoming.AccessToken) {
			// Handed over to this address before: respect any manual sign-out or account switch since then.
			if (sameText(marker.address, address)) {
				// A hand-off by 1.1.0.0 left RemoteAddress as it was, so Jellyfin web may still open or retry an old
				// address. Point just that address here while the entry still holds this server's session.
				if (target && sameId(target.Id, serverId) && target.AccessToken === incoming.AccessToken
					&& !sameText(target.RemoteAddress, address)) {
					target.RemoteAddress = address;
					stored.Servers = servers;
					localStorage.setItem(CREDENTIALS_KEY, JSON.stringify(stored));
					reloadOnce();
				}
				return;
			}
			// A bare-token marker comes from a bridge before 1.1.0.0, which stored the portal's Jellyfin URL. Under
			// another address Jellyfin web didn't find that entry and replaced the list with one for this address
			// and no token, so the session never arrived. The same goes for a marker written under another base
			// URL. Apply it once more per tab, unless the server has another session by now. When the earlier
			// hand-off is still in place, applying it again only records this address.
			if (!target || target.AccessToken !== incoming.AccessToken) {
				if ((target && target.AccessToken) || sessionStorage.getItem(REAPPLY_FLAG) === incoming.AccessToken) {
					return;
				}
				sessionStorage.setItem(REAPPLY_FLAG, incoming.AccessToken);
			}
		}

		// One entry for this server, first in the list: Jellyfin web takes the first entry that matches the address,
		// and other entries with this Id (such as one an older bridge left at the portal's Jellyfin URL) would point
		// it at another host.
		target = target || {};
		servers = servers.filter(function (server) {
			return server !== target && !sameId(server.Id, serverId);
		});
		servers.unshift(target);
		target.Id = incoming.Id;
		target.ManualAddress = address;
		target.LocalAddress = address;
		target.RemoteAddress = address;
		target.AccessToken = incoming.AccessToken;
		target.UserId = incoming.UserId;
		target.DateLastAccessed = Date.now();
		stored.Servers = servers;
		localStorage.setItem(CREDENTIALS_KEY, JSON.stringify(stored));
		localStorage.setItem(MARKER_KEY, JSON.stringify({ token: incoming.AccessToken, address: address }));
		reloadOnce();
	} catch (e) {
		if (window.console) {
			console.warn('HomePort SSO bridge:', e);
		}
	}
})();
