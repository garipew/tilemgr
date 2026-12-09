namespace Tilemgr.Application;

public class ExportTilemapApplication(ITilemapRepository repo)
{
	public async Task<TilemapExport?> ExportTilemap(int id)
	{
		var tilemap = await repo.GetById(id);

		if (tilemap is null)
		{
			return null;
		}

		return new TilemapExport(
			tilemap.Title,
			tilemap.Map.GetLength(1),
			tilemap.Map.GetLength(0),
			tilemap.Compress());
	}
}
