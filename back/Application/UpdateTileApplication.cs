using Tilemgr.Domain;

namespace Tilemgr.Application;

public class UpdateTileApplication(ITilemapRepository repo)
{
	public async Task<UpdateTileResult> UpdateTile(int id, int x, int y, byte tile) {
		Tilemap? tilemap = await repo.GetById(id);
		if (tilemap == null) {
			return UpdateTileResult.Failed(UpdateTileError.TilemapNotFound);
		}

		var outcome = tilemap.UpdateTile(x, y, tile);

		if (outcome != TileUpdateOutcome.Updated) {
			return UpdateTileResult.Failed(
				outcome == TileUpdateOutcome.OutOfBounds
					? UpdateTileError.OutOfBounds
					: UpdateTileError.TileIndexOutOfRange);
		}

		await repo.SaveChanges();
		return UpdateTileResult.Updated;
	}

}
