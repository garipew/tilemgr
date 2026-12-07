using Tilemgr.Domain;

namespace Tilemgr.Application;

public class UpdateTileApplication(ITilemapRepository repo)
{
	public async Task<bool> UpdateTile(int id, int x, int y, byte tile) {
		Tilemap? tilemap = await repo.GetById(id);
		if (tilemap == null) {
			return false;
		}
		return tilemap.UpdateTile(x, y, tile);
	}

}
