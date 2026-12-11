using Tilemgr.Domain;

namespace Tilemgr.Application;

public class GetTilemapApplication(ITilemapRepository repo)
{
	public Task<Tilemap?> GetById(int id) => repo.GetById(id);
}
