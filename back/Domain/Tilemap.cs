namespace Tilemgr.Domain;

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

	public bool UpdateTile(int x, int y, byte tile) {
		if (x < 0 || y < 0) return false;
		if (y >= Map.GetLength(0)) return false;
		if (x >= Map.GetLength(1)) return false;
		// TileCount + sentinel for no tile
		if (tile > TileCount) return false;
		Map[y,x] = tile;
		return true;
	}

	public void Rename(string newTitle) {
		Title = newTitle;
	}
}
