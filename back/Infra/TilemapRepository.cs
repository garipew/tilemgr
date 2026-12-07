using Tilemgr.Domain;
using Tilemgr.Application;

namespace Tilemgr.Infra;

public class TilemapRepository : ITilemapRepository
{
	private readonly TilemgrDbContext _ctx;

	public TilemapRepository(TilemgrDbContext ctx)
	{
		_ctx = ctx;
	}

	public Task<Tilemap?> GetById(int id) => _ctx.Tilemaps.FindAsync(id).AsTask();

	public async Task Add(Tilemap tilemap) => await _ctx.Tilemaps.AddAsync(tilemap);

	public Task SaveChanges() => _ctx.SaveChangesAsync();
}
