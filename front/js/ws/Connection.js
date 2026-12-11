class Connection {
	static hub = null;
	static tilemapId = null;

	static setStatus(text) {
		const title = document.getElementById("tilemap-title");
		if(title != null) {
			title.textContent = text;
		}
	}

	static async connect(id) {
		if(Connection.hub != null) {
			return;
		}

		Connection.tilemapId = id;

		const hub = new signalR.HubConnectionBuilder()
			.withUrl(apiUrl(HUB_PATH))
			.withAutomaticReconnect()
			.configureLogging(signalR.LogLevel.Warning)
			.build();

		Connection.hub = hub;

		hub.on("TilemapState", (tilemap) => Parser.load(tilemap));
		hub.on("TileUpdated", (x, y, tile) => Parser.update(x, y, tile));
		hub.on("TileUpdateRejected", (code, x, y, detail) => Parser.reject(code, x, y, detail));

		hub.onreconnecting(() => Connection.setStatus("Reconnecting…"));
		hub.onreconnected(() => {
			Connection.setStatus("Loading...");
			Connection.join().catch((error) => {
				console.error("Could not rejoin the tilemap.", error);
				Connection.setStatus("Connection failed");
			});
		});
		hub.onclose(() => Connection.setStatus("Disconnected"));

		await hub.start();
		await Connection.join();
	}

	static join() {
		return Connection.hub.invoke("JoinTilemap", Connection.tilemapId);
	}

	static send_update(e) {
		if(Connection.hub == null || Connection.hub.state !== signalR.HubConnectionState.Connected) {
			return;
		}
		if(tilemap_canvas.cam == null) {
			return;
		}

		const tile = tilemap_canvas.get_tile_pos(e.clientX, e.clientY);
		const tileIndex = erase ? 0 : palette_canvas.tile_selected;

		Connection.hub.invoke("UpdateTile", tile.x, tile.y, tileIndex).catch((error) => {
			console.error("Could not update the tile.", error);
		});
	}
}
