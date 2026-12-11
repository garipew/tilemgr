namespace Tilemgr.Domain;

/// <summary>
/// A run of equal tiles in row-major order. <see cref="Count"/> is capped at 255.
/// </summary>
public readonly record struct TileRun(byte Count, byte Tile);

/// <summary>
/// Result of attempting to write a tile into a map.
/// </summary>
public enum TileUpdateOutcome
{
	Updated,
	OutOfBounds,
	TileIndexOutOfRange,
}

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

	public TileUpdateOutcome UpdateTile(int x, int y, byte tile) {
		if (x < 0 || y < 0) return TileUpdateOutcome.OutOfBounds;
		if (y >= Map.GetLength(0)) return TileUpdateOutcome.OutOfBounds;
		if (x >= Map.GetLength(1)) return TileUpdateOutcome.OutOfBounds;
		// TileCount + sentinel for no tile
		if (tile > TileCount) return TileUpdateOutcome.TileIndexOutOfRange;
		Map[y,x] = tile;
		return TileUpdateOutcome.Updated;
	}

	public void Rename(string newTitle) {
		Title = newTitle;
	}

	/// <summary>
	/// Encodes the map as run-length pairs in row-major order. Runs may span rows and
	/// are split every 255 tiles. An empty map produces no runs.
	/// </summary>
	public IReadOnlyList<TileRun> Compress()
	{
		var runs = new List<TileRun>();

		if (Map.Length == 0)
		{
			return runs;
		}

		var count = 0;
		var last = Map[0, 0];

		foreach (var tile in Map)
		{
			if (tile == last && count < byte.MaxValue)
			{
				count++;
				continue;
			}

			runs.Add(new TileRun((byte)count, last));
			last = tile;
			count = 1;
		}

		runs.Add(new TileRun((byte)count, last));

		return runs;
	}
}
