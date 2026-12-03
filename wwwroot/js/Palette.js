class Palette extends Canvas {
	static TILE_SIZE = 64;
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
		super.draw();

		const selected = {
			x: (this.tile_selected - 1) % this.cols,
			y: Math.floor((this.tile_selected - 1) / this.cols)
		};
		const y_pos = (selected.y - this.view.y) * Canvas.hei;
		const start_row = Math.floor(this.view.y);
		const end_row = Math.min(Math.ceil(this.view.y + this.view.rows), this.rows);
		if(selected.y < start_row || selected.y > end_row) {
			return;
		}
		const x_pos = (selected.x - this.view.x) * Canvas.wid;

		this.ctx.strokeStyle = "#ff0000";
		this.ctx.strokeRect(x_pos, y_pos, Canvas.wid, Canvas.hei);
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
		const top_index = this.view == null ? 0 : Math.floor(this.view.y) * old_cols;

		const cell_height = Palette.TILE_SIZE * (Canvas.hei / Canvas.wid);
		const cols = Math.max(1, Math.round(width / Palette.TILE_SIZE));
		const visible_rows = Math.max(1, Math.round(height / cell_height));

		this.view = new Viewport(cols, visible_rows);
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
			this.view.y = Math.min(Math.floor(top_index / cols), max_scroll);
		}

		this.ctx.canvas.width = Canvas.wid * cols;
		this.ctx.canvas.height = Canvas.hei * visible_rows;

		this.clear();
		this.draw();
	}
}
