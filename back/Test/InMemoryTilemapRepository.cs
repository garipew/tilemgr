using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public sealed class InMemoryTilemapRepository : ITilemapRepository
{
	private readonly Dictionary<int, Tilemap> _tilemaps = new();

	public InMemoryTilemapRepository(params Tilemap[] tilemaps)
	{
		foreach (var tilemap in tilemaps)
		{
			_tilemaps[tilemap.Id] = tilemap;
		}
	}

	public Task<Tilemap?> GetById(int id) =>
		Task.FromResult(_tilemaps.GetValueOrDefault(id));
}
