using Tilemgr.Domain;

namespace Tilemgr.Presentation.DTO;

/// <summary>
/// A run of consecutive equal tiles in row-major order.
/// </summary>
/// <param name="Count">Number of tiles in the run, capped at 255.</param>
/// <param name="Tile">Zero-based tile index within the tileset. Zero is the empty tile.</param>
public sealed record TileRunResponse(int Count, int Tile);

/// <summary>
/// A tilemap and its tiles encoded as run-length pairs.
/// </summary>
/// <param name="Id">Unique identifier of the tilemap.</param>
/// <param name="CreatedAt">UTC date and time when the tilemap was created.</param>
/// <param name="Title">Human-readable name of the tilemap.</param>
/// <param name="TileWidth">Width of a single tile in pixels.</param>
/// <param name="TileHeight">Height of a single tile in pixels.</param>
/// <param name="TileCount">Number of usable tiles in the tileset.</param>
/// <param name="MapWidth">Number of tile columns in the map.</param>
/// <param name="MapHeight">Number of tile rows in the map.</param>
/// <param name="TilesetPath">URL path of the tileset image.</param>
/// <param name="Map">Tiles in row-major order, compressed as runs of equal tiles.</param>
public sealed record TilemapResponse(
	int Id,
	DateTime CreatedAt,
	string Title,
	int TileWidth,
	int TileHeight,
	int TileCount,
	int MapWidth,
	int MapHeight,
	string TilesetPath,
	IReadOnlyList<TileRunResponse> Map)
{
	public static TilemapResponse From(Tilemap tilemap) =>
		new(
			tilemap.Id,
			tilemap.CreatedAt,
			tilemap.Title,
			tilemap.TileWidth,
			tilemap.TileHeight,
			tilemap.TileCount,
			tilemap.Map.GetLength(1),
			tilemap.Map.GetLength(0),
			tilemap.TilesetPath,
			tilemap.Compress()
				.Select(run => new TileRunResponse(run.Count, run.Tile))
				.ToList());
}
