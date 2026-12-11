const API_BASE_URL = String(window.TILEMGR_CONFIG?.apiBaseUrl ?? "").replace(/\/+$/, "");
const HUB_PATH = window.TILEMGR_CONFIG?.hubPath || "/hubs/tilemaps";

function isAbsoluteUrl(value) {
	return /^[a-z][a-z0-9+.-]*:/i.test(value) || value.startsWith("//");
}

/**
 * Resolves a path against the configured API origin. An empty API_BASE_URL
 * keeps requests on the front-end origin, which is handy when both services
 * are served behind the same reverse proxy.
 */
function apiUrl(path) {
	const value = String(path ?? "");
	if(value === "" || isAbsoluteUrl(value)) {
		return value;
	}
	if(API_BASE_URL === "") {
		return value.startsWith("/") ? value : `/${value}`;
	}
	return `${API_BASE_URL}/${value.replace(/^\/+/, "")}`;
}
