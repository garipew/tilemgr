#!/bin/sh
set -eu

api_base_url="${API_BASE_URL:-http://localhost:5273}"
hub_path="${HUB_PATH:-/hubs/tilemaps}"
api_base_url="${api_base_url%/}"

cat > /usr/share/nginx/html/js/config.js <<EOF
window.TILEMGR_CONFIG = {
	apiBaseUrl: "${api_base_url}",
	hubPath: "${hub_path}",
};
EOF
