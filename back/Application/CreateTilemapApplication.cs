using Tilemgr.Domain;

namespace Tilemgr.Application;

public class CreateTilemapApplication(ITilemapRepository repo)
{
	public async Task<Tilemap?> CreateTilemap(
		int tileWidth,
		int tileHeight,
		int tileCount,
		string title,
		int mapWidth,
		int mapHeight,
		string tilesetPath)
	{
		if (tileWidth <= 0 || tileHeight <= 0 || tileCount < 0 || tileCount > byte.MaxValue)
		{
			return null;
		}

		if (mapWidth <= 0 || mapHeight <= 0)
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(tilesetPath))
		{
			return null;
		}

		// 0 is the sentinel value used for "no tile".
		var tilemap = new Tilemap
		{
			CreatedAt = DateTime.UtcNow,
			TileWidth = tileWidth,
			TileHeight = tileHeight,
			TileCount = tileCount,
			Title = title,
			Map = new byte[mapHeight, mapWidth],
			TilesetPath = tilesetPath,
		};

		await repo.Add(tilemap);
		await repo.SaveChanges();

		return tilemap;
	}
}
