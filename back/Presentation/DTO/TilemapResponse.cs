using Tilemgr.Domain;

namespace Tilemgr.Presentation.DTO;

public sealed record TilemapResponse(
	int Id,
	DateTime CreatedAt,
	int TileWidth,
	int TileHeight,
	int TileCount,
	string Title,
	int[][] Map,
	string TilesetPath)
{
	public static TilemapResponse From(Tilemap tilemap)
	{
		var map = new int[tilemap.Map.GetLength(0)][];

		for (var y = 0; y < tilemap.Map.GetLength(0); y++)
		{
			map[y] = new int[tilemap.Map.GetLength(1)];

			for (var x = 0; x < tilemap.Map.GetLength(1); x++)
			{
				map[y][x] = tilemap.Map[y, x];
			}
		}

		return new TilemapResponse(
			tilemap.Id,
			tilemap.CreatedAt,
			tilemap.TileWidth,
			tilemap.TileHeight,
			tilemap.TileCount,
			tilemap.Title,
			map,
			tilemap.TilesetPath);
	}
}
