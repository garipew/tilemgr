namespace Tilemgr.Application;

public class DeleteTilemapApplication(ITilemapRepository repo, IImageStorage imgStorage)
{
	public async Task<bool> DeleteTilemap(int id)
	{
		var tilemap = await repo.GetById(id);

		if (tilemap is null)
		{
			return false;
		}

		await repo.Remove(tilemap);
		await repo.SaveChanges();

		await imgStorage.Delete(tilemap.TilesetPath);

		return true;
	}
}
