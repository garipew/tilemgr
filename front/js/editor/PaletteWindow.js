class PaletteWindow extends Canvas{
	static TILE_SIZE = 64;
	static PADDING = 1;
	static SELECTION = cssColor("--selection");
	tile_selected;
	frame_count;
	observer;

	constructor(ctx) {
		super(ctx);
		this.tile_selected = 1;
		this.frame_count = 0;

		this.observer = new ResizeObserver(() => this.reflow());
		this.observer.observe(ctx.canvas.parentElement);
	}

	draw() {
		if(this.cam == null || this.map == null) {
			return;
		}

		const start_row = Math.floor(this.cam.y);
		const end_row = Math.min(Math.ceil(this.cam.y + this.cam.rows), this.rows);
		const start_col = Math.floor(this.cam.x);
		const end_col = Math.min(Math.ceil(this.cam.x + this.cam.cols), this.cols);

		const padding = Math.max(0, Math.min(
			PaletteWindow.PADDING,
			Math.floor((Math.min(Canvas.wid, Canvas.hei) - 1) / 2)
		));
		const tile_width = Canvas.wid - padding * 2;
		const tile_height = Canvas.hei - padding * 2;

		for(let i = start_row; i < end_row; i++) {
			const y_pos = (i - this.cam.y) * Canvas.hei;
			for(let j = start_col; j < end_col; j++) {
				const x_pos = (j - this.cam.x) * Canvas.wid;
				const tile = this.map[i][j];

				// Fill the padding ring around the selected tile with the selection color.
				if(tile === this.tile_selected && padding > 0) {
					this.ctx.fillStyle = PaletteWindow.SELECTION;
					this.ctx.fillRect(x_pos, y_pos, Canvas.wid, padding);
					this.ctx.fillRect(x_pos, y_pos + Canvas.hei - padding, Canvas.wid, padding);
					this.ctx.fillRect(x_pos, y_pos + padding, padding, tile_height);
					this.ctx.fillRect(x_pos + Canvas.wid - padding, y_pos + padding, padding, tile_height);
				}

				if(tile == null || tile == 0 || tile > Canvas.frames.length) {
					continue;
				}

				this.ctx.drawImage(
					Canvas.atlas,
					Canvas.frames[tile-1].x, Canvas.frames[tile-1].y, Canvas.wid, Canvas.hei,
					x_pos + padding, y_pos + padding, tile_width, tile_height
				);
			}
		}
	}

	gen_selectormap(count) {
		this.frame_count = count;
		this.reflow();
	}

	reflow() {
		if(this.frame_count <= 0 || Canvas.wid == null || Canvas.hei == null) {
			return;
		}

		const container = this.ctx.canvas.parentElement;
		if(container == null) {
			return;
		}

		const width = container.clientWidth;
		const height = container.clientHeight;
		if(width <= 0 || height <= 0) {
			return;
		}

		const old_cols = this.cols || 0;
		const top_index = this.cam == null ? 0 : Math.floor(this.cam.y) * old_cols;

		const cell_height = PaletteWindow.TILE_SIZE * (Canvas.hei / Canvas.wid);
		const cols = Math.max(1, Math.round(width / PaletteWindow.TILE_SIZE));
		const visible_rows = Math.max(1, Math.round(height / cell_height));

		this.cam = new Camera(cols, visible_rows);
		this.cols = cols;

		this.map = Array.from( { length: Math.ceil(this.frame_count / cols) },
			(_, i) => Array.from( { length: cols },
				(_, j) =>  i * cols + j + 1));

		if(this.frame_count % cols > 0) {
			this.map[this.map.length - 1].splice(this.frame_count % cols);
		}

		this.rows = this.map.length;

		const max_scroll = Math.max(0, this.rows - visible_rows);
		if(old_cols > 0 && max_scroll > 0) {
			this.cam.y = Math.min(Math.floor(top_index / cols), max_scroll);
		}

		this.ctx.canvas.width = Canvas.wid * cols;
		this.ctx.canvas.height = Canvas.hei * visible_rows;

		this.clear();
		this.draw();
	}
}
