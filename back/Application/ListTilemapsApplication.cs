using Tilemgr.Domain;

namespace Tilemgr.Application;

public class ListTilemapsApplication(ITilemapRepository repo)
{
	public Task<IReadOnlyList<Tilemap>> GetAll() => repo.GetAll();
}
