using Tilemgr.Domain;

namespace Tilemgr.Presentation.DTO;

public sealed record TileRunResponse(int Count, int Tile);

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
