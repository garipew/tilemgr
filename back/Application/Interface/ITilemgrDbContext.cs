using Tilemgr.Domain;

namespace Tilemgr.Application;

public interface ITilemapRepository
{
	Task<Tilemap?> GetById(int id);
	Task Add(Tilemap tilemap);
	Task SaveChanges();
}
