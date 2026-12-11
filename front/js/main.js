const viewport = document.getElementById("viewport");
const palette = document.getElementById("palette");
const tilemap_canvas = new Canvas(viewport.getContext("2d"));
const palette_canvas = new PaletteWindow(palette.getContext("2d"), document.getElementById("sidebar"), document.querySelector("main"));

let mouse = {down: false, grab: null}
let erase = false
let scroll = false;
viewport.addEventListener("contextmenu", (e) => {
	e.preventDefault();
});

viewport.addEventListener("mousedown", (e) => {
	mouse.down = true
	scroll = e.button == 1;
	if(scroll) {
		mouse.grab = tilemap_canvas.get_tile_pos(e.clientX, e.clientY);
		viewport.style.cursor = "grabbing";
		return;
	}
	erase = e.button == 2;
	Connection.send_update(e)
})

viewport.addEventListener("mouseup", (e) => {
	mouse.down = false
	viewport.style.cursor = "pointer";
	mouse.grab = null;
})

viewport.addEventListener("mousemove", (e) => {
	if(!mouse.down) {
		return
	}
	if(scroll) {
		const mouse_pos = tilemap_canvas.get_tile_pos(e.clientX, e.clientY);

		tilemap_canvas.cam.x -= mouse_pos.x - mouse.grab.x;

		if(tilemap_canvas.cam.x < 0) {
			tilemap_canvas.cam.x = 0;
		} else if(tilemap_canvas.cam.x >= tilemap_canvas.cols) {
			tilemap_canvas.cam.x = tilemap_canvas.cam.cols - 1;
		}

		tilemap_canvas.cam.y -= mouse_pos.y - mouse.grab.y;

		if(tilemap_canvas.cam.y < 0) {
			tilemap_canvas.cam.y = 0;
		} else if(tilemap_canvas.cam.y >= tilemap_canvas.rows) {
			tilemap_canvas.cam.y = tilemap_canvas.cam.rows - 1;
		}
		tilemap_canvas.clear();
		tilemap_canvas.draw();
		return;
	}
	Connection.send_update(e)
})

viewport.addEventListener("mouseleave", (e) => {
	mouse.down = false
})

viewport.addEventListener("wheel", (e) => {
	let ratio = -1;
	if(e.deltaY > 0) {
		ratio = 1;
	}
	tilemap_canvas.zoom(ratio);
})

palette.addEventListener("mousedown", (e) => {
	if(palette_canvas.cam == null) {
		return;
	}
	const tile = palette_canvas.get_tile_pos(e.clientX, e.clientY);

	const idx = tile.x + tile.y * palette_canvas.cam.cols;
	if(e.button === 0) {
		if(idx < 0 || idx >= Canvas.frames.length) {
			return;
		}
		palette_canvas.tile_selected = idx + 1;
		palette_canvas.clear();
		palette_canvas.draw();
	}
})

palette.addEventListener("wheel", (e) => {
	let scroll = -0.5;
	if(e.deltaY > 0) {
		scroll = 0.5;
	}
	palette_canvas.scroll_vertical(scroll);
})

const splitter = document.getElementById("splitter");
const sidebar = document.getElementById("sidebar");
const main = document.querySelector("main");

let sidebar_drag = null;

splitter.addEventListener("mousedown", (e) => {
	if(e.button !== 0) {
		return;
	}
	e.preventDefault();
	sidebar_drag = {
		start_x: e.clientX,
		start_width: sidebar.getBoundingClientRect().width
	};
	splitter.classList.add("dragging");
	document.body.style.cursor = "col-resize";
	document.body.style.userSelect = "none";
});

window.addEventListener("mousemove", (e) => {
	if(sidebar_drag == null) {
		return;
	}

	const min_sidebar = 160;
	const min_canvas = 200;
	const max_sidebar = main.clientWidth - splitter.getBoundingClientRect().width - min_canvas;
	const next_width = Math.min(
		Math.max(sidebar_drag.start_width + (e.clientX - sidebar_drag.start_x), min_sidebar),
		Math.max(min_sidebar, max_sidebar)
	);

	sidebar.style.width = `${next_width}px`;
});

window.addEventListener("mouseup", () => {
	if(sidebar_drag == null) {
		return;
	}
	sidebar_drag = null;
	splitter.classList.remove("dragging");
	document.body.style.cursor = "";
	document.body.style.userSelect = "";
});

window.addEventListener("blur", () => {
	if(sidebar_drag == null) {
		return;
	}
	sidebar_drag = null;
	splitter.classList.remove("dragging");
	document.body.style.cursor = "";
	document.body.style.userSelect = "";
});

function getTilemapId() {
	const match = location.pathname.match(/\/tilemaps\/(\d+)\/?$/);
	return match == null ? null : Number(match[1]);
}

const tilemapId = getTilemapId();

if(tilemapId == null) {
	document.getElementById("tilemap-title").textContent = "Tilemap not found";
} else {
	document.getElementById("export-btn").href = apiUrl(`/tilemaps/${tilemapId}/export`);
	Connection.connect(tilemapId).catch((error) => {
		console.error("Could not connect to the tilemap hub.", error);
		document.getElementById("tilemap-title").textContent = "Connection failed";
	});
}
