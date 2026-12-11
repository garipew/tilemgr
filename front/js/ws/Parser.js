class Parser {
	/**
	 * Expands the API's run-length pairs into a row-major map.
	 * Runs are { count, tile } objects in row-major order.
	 */
	static decompress(runs, width, height) {
		const map = Array.from({ length: height }, () => new Uint8Array(width));
		let x = 0;
		let y = 0;

		for(const run of runs) {
			for(let i = 0; i < run.count; i++) {
				map[y][x] = run.tile;
				x++;
				if(x >= width) {
					x = 0;
					y++;
					if(y >= height) {
						return map;
					}
				}
			}
		}

		return map;
	}

	static setTitle(title) {
		document.title = `${title} - Tilemap Editor`;
		const heading = document.getElementById("tilemap-title");
		if(heading != null) {
			heading.textContent = title;
		}
	}

	static redraw() {
		tilemap_canvas.clear();
		tilemap_canvas.draw();
		palette_canvas.clear();
		palette_canvas.draw();
	}

	static async load(tilemap) {
		tilemap_canvas.restore(tilemap);
		Parser.setTitle(tilemap.title);

		try {
			await Canvas.load_tileset(
				apiUrl(tilemap.tilesetPath),
				tilemap.tileWidth,
				tilemap.tileHeight,
				tilemap.tileCount
			);
		} catch(error) {
			console.error("Could not load the tileset image.", error);
			Parser.redraw();
			return;
		}

		palette_canvas.gen_selectormap(tilemap.tileCount);
		Parser.redraw();
	}

	static update(x, y, tile) {
		tilemap_canvas.update(x, y, tile);
		Parser.redraw();
	}

	static reject(code, x, y, detail) {
		console.warn(`Tile update rejected (${code}) at (${x}, ${y}): ${detail}`);
	}
}
