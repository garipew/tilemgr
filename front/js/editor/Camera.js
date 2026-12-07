class Camera {
	static MIN_COLS = 5;
	static MIN_ROWS = 5;
	cols;
	rows;
	x;
	y;

	constructor(cols, rows) {
		this.cols = cols;
		this.rows = rows;

		this.x = 0;
		this.y = 0;
	}

	zoom(ratio) {
		this.cols += ratio;
		if(this.cols < Camera.MIN_COLS) {
			this.cols = Camera.MIN_COLS;
		}
		this.rows += ratio;
		if(this.rows < Camera.MIN_ROWS) {
			this.rows = Camera.MIN_ROWS;
		}
	}
}
