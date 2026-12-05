function cssColor(name) {
	return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

class Canvas {
	static BACKGROUND = cssColor("--canvas-bg");
	static atlas = new Image();
	static frames = null;
	static wid;
	static hei;
	ctx;
	cols;
	rows;
	map;
	cam;

	constructor(ctx) {
		this.ctx = ctx;
	}

	scroll_vertical(value) {
		this.cam.y += value;
		const max = Math.max(0, this.rows - this.cam.rows);
		this.cam.y = Math.min(Math.max(this.cam.y, 0), max);
		this.clear();
		this.draw();
	}

	scroll_horizontal(value) {
		this.cam.x += value;
		const max = Math.max(0, this.cols - this.cam.cols);
		this.cam.x = Math.min(Math.max(this.cam.x, 0), max);
		this.clear();
		this.draw();
	}

	zoom(ratio) {
		this.cam.zoom(ratio);
		if(this.cam.cols > this.cols) {
			this.cam.cols = this.cols;
		}
		if(this.cam.rows > this.rows) {
			this.cam.rows = this.rows;
		}
		this.ctx.canvas.width = Canvas.wid * this.cam.cols;
		this.ctx.canvas.height = Canvas.hei * this.cam.rows;
		this.clear();
		this.draw();
	}

	restore(canvas, decompressed) {
		this.cols = canvas.Wid
		this.rows = canvas.Hei

		Canvas.wid = canvas.TileWid;
		Canvas.hei = canvas.TileHei;

		this.cam = new Camera(Math.min(this.cols, 20), Math.min(this.rows, 20));

		this.map = decompressed;

		this.ctx.canvas.width = Canvas.wid * this.cam.cols;
		this.ctx.canvas.height = Canvas.hei * this.cam.rows;
	}

	static load_atlas(msg) {
		Canvas.frames = msg.frames.slice()
		Canvas.atlas.src = "/" + msg.ImgPath
	}

	update(x, y, tile) {
		if(x === undefined || y === undefined || tile === undefined) {
			return;
		}
		if(x < 0 || x >= this.cols) {
			return;
		}
		if(y < 0 || y >= this.rows) {
			return;
		}
		if(tile < 0 || tile > Canvas.frames.length) {
			return;
		}
		this.map[y][x] = tile;
	}

	clear() {
		this.ctx.fillStyle = Canvas.BACKGROUND;
		this.ctx.fillRect(0, 0, this.ctx.canvas.width, this.ctx.canvas.height);
	}

	draw() {
		if(this.map == null) {
			return;
		}
		const start_row = Math.floor(this.cam.y);
		const end_row = Math.min(Math.ceil(this.cam.y + this.cam.rows), this.rows);
		const start_col = Math.floor(this.cam.x);
		const end_col = Math.min(Math.ceil(this.cam.x + this.cam.cols), this.cols);
		for(let i = start_row; i < end_row; i++) {
			const y_pos = (i - this.cam.y) * Canvas.hei;
			for(let j = start_col; j < end_col; j++) {
				const x_pos = (j - this.cam.x) * Canvas.wid;
				const tile = this.map[i][j];
				if(tile == null || tile == 0 || tile > Canvas.frames.length) {
					continue;
				}
				this.ctx.drawImage(
					Canvas.atlas,
					Canvas.frames[tile-1].x, Canvas.frames[tile-1].y, Canvas.wid, Canvas.hei,
					x_pos, y_pos, Canvas.wid, Canvas.hei
				);
			}
		}
	}

	get_tile_pos(screen_x, screen_y) {
		const rect = this.ctx.canvas.getBoundingClientRect();
		const tileW = rect.width / this.cam.cols;
		const tileH = rect.height / this.cam.rows;

		return {
			x: Math.floor(((screen_x - rect.left) / tileW) + this.cam.x),
			y: Math.floor(((screen_y - rect.top) / tileH) + this.cam.y)
		}
	}
}
