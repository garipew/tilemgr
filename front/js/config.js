// Defaults for local development. The Docker image rewrites this file at
// container start from the API_BASE_URL and HUB_PATH environment variables.
window.TILEMGR_CONFIG = {
	apiBaseUrl: "http://localhost:5273",
	hubPath: "/hubs/tilemaps",
};
