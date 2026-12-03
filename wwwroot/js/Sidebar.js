class Sidebar {
	static DRAG_BUTTON = 1;

	constructor(element, bounds) {
		this.element = element;
		this.bounds = bounds;
		this.dragging = false;
		this.offset = { x: 0, y: 0 };

		element.addEventListener("mousedown", (e) => this.start(e));
		element.addEventListener("auxclick", (e) => {
			if(e.button === Sidebar.DRAG_BUTTON) {
				e.preventDefault();
			}
		});
		window.addEventListener("mousemove", (e) => this.move(e));
		window.addEventListener("mouseup", () => this.stop());
		window.addEventListener("blur", () => this.stop());
	}

	start(e) {
		if(e.button !== Sidebar.DRAG_BUTTON) {
			return;
		}
		e.preventDefault();

		const rect = this.element.getBoundingClientRect();
		const bounds = this.bounds.getBoundingClientRect();

		// Freeze the current size and position so dragging doesn't resize the panel.
		this.element.style.width = `${rect.width}px`;
		this.element.style.height = `${rect.height}px`;
		this.element.style.left = `${rect.left - bounds.left}px`;
		this.element.style.top = `${rect.top - bounds.top}px`;
		this.element.style.right = "auto";
		this.element.style.bottom = "auto";

		this.offset.x = e.clientX - rect.left;
		this.offset.y = e.clientY - rect.top;
		this.dragging = true;
		this.element.classList.add("dragging");
	}

	move(e) {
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

	stop() {
		this.dragging = false;
		this.element.classList.remove("dragging");
	}
}
