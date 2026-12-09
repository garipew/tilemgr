using Tilemgr.Domain;

namespace Tilemgr.Application;

public class CreateTilemapApplication(ITilemapRepository repo, IImageStorage imgStorage)
{
	public async Task<Tilemap?> CreateTilemap(
		int tileWidth,
		int tileHeight,
		string title,
		int mapWidth,
		int mapHeight,
		Stream tilesetImage)
	{
		if (tileWidth <= 0 || tileHeight <= 0)
		{
			return null;
		}

		if (mapWidth <= 0 || mapHeight <= 0)
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(title))
		{
			return null;
		}

		var storedImg = await imgStorage.Save(tilesetImage);

		if (storedImg is null)
		{
			return null;
		}

		var tileCount = (long)(storedImg.Width / tileWidth) *
			(storedImg.Height / tileHeight);

		// The map stores tile ids as bytes, so 255 is the highest usable tile count.
		if (tileCount <= 0 || tileCount > byte.MaxValue)
		{
			await imgStorage.Delete(storedImg.Location);
			return null;
		}

		// 0 is the sentinel value used for "no tile".
		var tilemap = new Tilemap
		{
			CreatedAt = DateTime.UtcNow,
			TileWidth = tileWidth,
			TileHeight = tileHeight,
			TileCount = (int)tileCount,
			Title = title,
			Map = new byte[mapHeight, mapWidth],
			TilesetPath = storedImg.Location,
		};

		try
		{
			await repo.Add(tilemap);
			await repo.SaveChanges();
		}
		catch
		{
			await imgStorage.Delete(storedImg.Location);
			throw;
		}

		return tilemap;
	}
}
