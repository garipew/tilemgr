using Tilemgr.Domain;

namespace Tilemgr.Application;

public interface ITilemapRepository
{
	Task<Tilemap?> GetById(int id);
	Task<IReadOnlyList<Tilemap>> GetAll();
	Task Add(Tilemap tilemap);
	Task Remove(Tilemap tilemap);
	Task SaveChanges();
}
