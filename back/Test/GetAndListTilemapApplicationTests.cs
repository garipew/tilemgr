using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public class GetAndListTilemapApplicationTests
{
	private static Tilemap CreateTilemap(int id) => new()
	{
		Id = id,
		CreatedAt = DateTime.UtcNow,
		TileWidth = 16,
		TileHeight = 16,
		TileCount = 3,
		Title = $"Tilemap {id}",
		TilesetPath = "tileset.png",
		Map = new byte[2, 3],
	};

	[Fact]
	public async Task GetById_WithExistingId_ReturnsTilemap()
	{
		var tilemap = CreateTilemap(id: 1);
		var application = new GetTilemapApplication(new InMemoryTilemapRepository(tilemap));

		Assert.Same(tilemap, await application.GetById(1));
	}

	[Fact]
	public async Task GetById_WithUnknownId_ReturnsNull()
	{
		var application = new GetTilemapApplication(new InMemoryTilemapRepository(CreateTilemap(id: 1)));

		Assert.Null(await application.GetById(99));
	}

	[Fact]
	public async Task GetAll_ReturnsEveryTilemapOrderedById()
	{
		var second = CreateTilemap(id: 2);
		var first = CreateTilemap(id: 1);
		var application = new ListTilemapsApplication(new InMemoryTilemapRepository(second, first));

		var tilemaps = await application.GetAll();

		Assert.Equal(new[] { first, second }, tilemaps);
	}

	[Fact]
	public async Task GetAll_WithNoTilemaps_ReturnsEmpty()
	{
		var application = new ListTilemapsApplication(new InMemoryTilemapRepository());

		Assert.Empty(await application.GetAll());
	}
}
