class Sidebar {
	static DRAG_BUTTON = 1;
	static MIN_WIDTH = 160;
	static MIN_HEIGHT = 160;
	static CORNERS = ["nw", "ne", "sw", "se"];

	constructor(element, bounds) {
		this.element = element;
		this.bounds = bounds;
		this.dragging = false;
		this.resizing = null;
		this.offset = { x: 0, y: 0 };

		element.addEventListener("mousedown", (e) => this.start_drag(e));
		element.addEventListener("auxclick", (e) => {
			if(e.button === Sidebar.DRAG_BUTTON) {
				e.preventDefault();
			}
		});

		for(const corner of Sidebar.CORNERS) {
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
		if(e.button !== Sidebar.DRAG_BUTTON) {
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
		const min_width = Math.min(Sidebar.MIN_WIDTH, bounds.width);
		const min_height = Math.min(Sidebar.MIN_HEIGHT, bounds.height);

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
}
