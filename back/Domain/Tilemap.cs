namespace Domain;

public class Tilemap
{
	public int Id { get; set; }
	public DateTime CreatedAt { get; set; }
	public int TileWidth { get; set; }
	public int TileHeight { get; set; }
	public int TileCount { get; set; }
	public string Title { get; set; } = null!;
	public byte[,] Map { get; set; } = null!;
	public string TilesetPath { get; set; } = null!;

	public void UpdateTile(int x, int y, int tile) {
		if (y >= Map.GetLength(0)) {
			return;
		}
		if (x >= Map.GetLength(1)) {
			return;
		}
		if (tile > TileCount) {
			return;
		}
		Map[y][x] = tile;
	}

	public void Rename(string newTitle) {
		Title = newTitle;
	}
}
