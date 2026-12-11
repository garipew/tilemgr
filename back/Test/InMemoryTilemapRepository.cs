using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public sealed class InMemoryTilemapRepository : ITilemapRepository
{
	private readonly Dictionary<int, Tilemap> _tilemaps = new();
	private int _nextId = 1;

	public InMemoryTilemapRepository(params Tilemap[] tilemaps)
	{
		foreach (var tilemap in tilemaps)
		{
			_tilemaps[tilemap.Id] = tilemap;
			_nextId = Math.Max(_nextId, tilemap.Id + 1);
		}
	}

	public int Count => _tilemaps.Count;
	public int SaveCount { get; private set; }

	public Task<Tilemap?> GetById(int id) =>
		Task.FromResult(_tilemaps.GetValueOrDefault(id));

	public Task<IReadOnlyList<Tilemap>> GetAll() =>
		Task.FromResult<IReadOnlyList<Tilemap>>(_tilemaps.Values.OrderBy(t => t.Id).ToList());

	public Task Add(Tilemap tilemap)
	{
		if (tilemap.Id == 0)
		{
			tilemap.Id = _nextId++;
		}
		else
		{
			_nextId = Math.Max(_nextId, tilemap.Id + 1);
		}

		_tilemaps[tilemap.Id] = tilemap;
		return Task.CompletedTask;
	}

	public Task Remove(Tilemap tilemap)
	{
		_tilemaps.Remove(tilemap.Id);
		return Task.CompletedTask;
	}

	public Task SaveChanges()
	{
		SaveCount++;
		return Task.CompletedTask;
	}
}
