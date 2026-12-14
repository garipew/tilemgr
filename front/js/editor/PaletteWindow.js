class PaletteWindow extends Canvas{
	static DRAG_BUTTON = 1;
	static MIN_WIDTH = 160;
	static MIN_HEIGHT = 160;
	static CORNERS = ["nw", "ne", "sw", "se"];
	static TILE_SIZE = 64;
	static PADDING = 1;
	static SELECTION = cssColor("--selection");
	tile_selected;
	frame_count;
	observer;

	constructor(ctx, element, bounds) {
		super(ctx);
		this.tile_selected = 1;
		this.frame_count = 0;

		this.observer = new ResizeObserver(() => this.reflow());
		this.observer.observe(ctx.canvas.parentElement);
		this.element = element;
		this.bounds = bounds;
		this.dragging = false;
		this.resizing = null;
		this.offset = { x: 0, y: 0 };

		element.addEventListener("mousedown", (e) => this.start_drag(e));
		element.addEventListener("auxclick", (e) => {
			if(e.button === PaletteWindow.DRAG_BUTTON) {
				e.preventDefault();
			}
		});

		for(const corner of PaletteWindow.CORNERS) {
			const handle = document.createElement("div");
			handle.className = `resize-handle ${corner}`;
			handle.addEventListener("mousedown", (e) => this.start_resize(e, corner));
			element.appendChild(handle);
		}

		window.addEventListener("mousemove", (e) => this.move(e));
		window.addEventListener("mouseup", () => this.stop());
		window.addEventListener("blur", () => this.stop());
	}

	freeze() {
		const rect = this.element.getBoundingClientRect();
		const bounds = this.bounds.getBoundingClientRect();

		// Freeze the current size and position so the panel keeps its dimensions.
		this.element.style.width = `${rect.width}px`;
		this.element.style.height = `${rect.height}px`;
		this.element.style.left = `${rect.left - bounds.left}px`;
		this.element.style.top = `${rect.top - bounds.top}px`;
		this.element.style.right = "auto";
		this.element.style.bottom = "auto";

		return rect;
	}

	start_drag(e) {
		if(e.button !== PaletteWindow.DRAG_BUTTON) {
			return;
		}
		e.preventDefault();

		const rect = this.freeze();

		this.offset.x = e.clientX - rect.left;
		this.offset.y = e.clientY - rect.top;
		this.dragging = true;
		this.element.classList.add("dragging");
	}

	start_resize(e, corner) {
		if(e.button !== 0) {
			return;
		}
		e.preventDefault();
		e.stopPropagation();

		const rect = this.freeze();
		const bounds = this.bounds.getBoundingClientRect();

		this.resizing = {
			corner,
			pointer_x: e.clientX,
			pointer_y: e.clientY,
			left: rect.left - bounds.left,
			top: rect.top - bounds.top,
			right: rect.right - bounds.left,
			bottom: rect.bottom - bounds.top
		};
		this.element.classList.add("resizing");
	}

	move(e) {
		if(this.resizing != null) {
			this.move_resize(e);
			return;
		}
		if(!this.dragging) {
			return;
		}
		e.preventDefault();

		const bounds = this.bounds.getBoundingClientRect();
		const max_left = Math.max(0, bounds.width - this.element.offsetWidth);
		const max_top = Math.max(0, bounds.height - this.element.offsetHeight);

		const left = Math.min(Math.max(e.clientX - bounds.left - this.offset.x, 0), max_left);
		const top = Math.min(Math.max(e.clientY - bounds.top - this.offset.y, 0), max_top);

		this.element.style.left = `${left}px`;
		this.element.style.top = `${top}px`;
	}

	move_resize(e) {
		e.preventDefault();

		const state = this.resizing;
		const bounds = this.bounds.getBoundingClientRect();
		const dx = e.clientX - state.pointer_x;
		const dy = e.clientY - state.pointer_y;
		const min_width = Math.min(PaletteWindow.MIN_WIDTH, bounds.width);
		const min_height = Math.min(PaletteWindow.MIN_HEIGHT, bounds.height);

		let left = state.left;
		let top = state.top;
		let right = state.right;
		let bottom = state.bottom;

		if(state.corner.includes("w")) {
			left = Math.min(Math.max(state.left + dx, 0), state.right - min_width);
		} else {
			right = Math.max(Math.min(state.right + dx, bounds.width), state.left + min_width);
		}

		if(state.corner.includes("n")) {
			top = Math.min(Math.max(state.top + dy, 0), state.bottom - min_height);
		} else {
			bottom = Math.max(Math.min(state.bottom + dy, bounds.height), state.top + min_height);
		}

		this.element.style.left = `${left}px`;
		this.element.style.top = `${top}px`;
		this.element.style.width = `${right - left}px`;
		this.element.style.height = `${bottom - top}px`;
	}

	stop() {
		this.dragging = false;
		this.resizing = null;
		this.element.classList.remove("dragging", "resizing");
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
