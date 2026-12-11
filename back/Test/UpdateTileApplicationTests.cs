using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public class UpdateTileApplicationTests
{
	private const int TileCount = 3;

	// Map is 2 rows (y) by 3 columns (x), so x is 0..2 and y is 0..1.
	private static Tilemap CreateTilemap(int id = 1) => new()
	{
		Id = id,
		CreatedAt = DateTime.UtcNow,
		TileWidth = 16,
		TileHeight = 16,
		TileCount = TileCount,
		Title = "Test tilemap",
		TilesetPath = "tileset.png",
		Map = new byte[2, 3],
	};

	private static (UpdateTileApplication Application, Tilemap Tilemap) CreateApplication(int id = 1)
	{
		var tilemap = CreateTilemap(id);
		var repository = new InMemoryTilemapRepository(tilemap);
		return (new UpdateTileApplication(repository), tilemap);
	}

	[Fact]
	public async Task UpdateTile_WithValidCoordinates_ReturnsSuccessAndUpdatesMap()
	{
		var (application, tilemap) = CreateApplication();

		var result = await application.UpdateTile(tilemap.Id, 2, 1, 2);

		Assert.True(result.Success);
		Assert.Null(result.Error);
		Assert.Equal((byte)2, tilemap.Map[1, 2]);
	}

	[Fact]
	public async Task UpdateTile_WithZeroTile_ReturnsSuccessAndUpdatesMap()
	{
		var (application, tilemap) = CreateApplication();
		tilemap.Map[0, 0] = 1;

		var result = await application.UpdateTile(tilemap.Id, 0, 0, 0);

		Assert.True(result.Success);
		Assert.Equal((byte)0, tilemap.Map[0, 0]);
	}

	[Fact]
	public async Task UpdateTile_WithTileEqualToTileCount_ReturnsSuccessAndUpdatesMap()
	{
		var (application, tilemap) = CreateApplication();

		var result = await application.UpdateTile(tilemap.Id, 0, 0, TileCount);

		Assert.True(result.Success);
		Assert.Equal((byte)TileCount, tilemap.Map[0, 0]);
	}

	[Fact]
	public async Task UpdateTile_OverwritesExistingTile()
	{
		var (application, tilemap) = CreateApplication();
		tilemap.Map[0, 0] = 1;

		var result = await application.UpdateTile(tilemap.Id, 0, 0, 2);

		Assert.True(result.Success);
		Assert.Equal((byte)2, tilemap.Map[0, 0]);
	}

	[Fact]
	public async Task UpdateTile_OnlyChangesTheTargetTile()
	{
		var (application, tilemap) = CreateApplication();
		tilemap.Map[0, 1] = 1;
		tilemap.Map[1, 0] = 2;

		var result = await application.UpdateTile(tilemap.Id, 2, 1, 3);

		Assert.True(result.Success);
		Assert.Equal((byte)3, tilemap.Map[1, 2]);
		Assert.Equal((byte)1, tilemap.Map[0, 1]);
		Assert.Equal((byte)2, tilemap.Map[1, 0]);
		Assert.Equal((byte)0, tilemap.Map[0, 0]);
	}

	[Fact]
	public async Task UpdateTile_WithUnknownTilemap_ReturnsTilemapNotFound()
	{
		var (application, _) = CreateApplication(id: 1);

		var result = await application.UpdateTile(99, 0, 0, 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.TilemapNotFound, result.Error);
	}

	[Fact]
	public async Task UpdateTile_UpdatesTheTilemapMatchingTheRequestedId()
	{
		var first = CreateTilemap(id: 1);
		var second = CreateTilemap(id: 2);
		var repository = new InMemoryTilemapRepository(first, second);
		var application = new UpdateTileApplication(repository);

		var result = await application.UpdateTile(second.Id, 1, 1, 2);

		Assert.True(result.Success);
		Assert.Equal((byte)2, second.Map[1, 1]);
		Assert.Equal((byte)0, first.Map[1, 1]);
	}

	[Theory]
	[InlineData(-1, 0)]
	[InlineData(0, -1)]
	[InlineData(-1, -1)]
	public async Task UpdateTile_WithNegativeCoordinates_ReturnsOutOfBounds(int x, int y)
	{
		var (application, tilemap) = CreateApplication();

		var result = await application.UpdateTile(tilemap.Id, x, y, 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.OutOfBounds, result.Error);
		Assert.All(tilemap.Map.Cast<byte>(), tile => Assert.Equal((byte)0, tile));
	}

	[Theory]
	[InlineData(3, 0)] // x == width
	[InlineData(0, 2)] // y == height
	[InlineData(3, 2)] // both out of bounds
	public async Task UpdateTile_WithCoordinatesOutsideMap_ReturnsOutOfBounds(int x, int y)
	{
		var (application, tilemap) = CreateApplication();

		var result = await application.UpdateTile(tilemap.Id, x, y, 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.OutOfBounds, result.Error);
		Assert.All(tilemap.Map.Cast<byte>(), tile => Assert.Equal((byte)0, tile));
	}

	[Fact]
	public async Task UpdateTile_WithTileGreaterThanTileCount_ReturnsTileIndexOutOfRange()
	{
		var (application, tilemap) = CreateApplication();

		var result = await application.UpdateTile(tilemap.Id, 0, 0, TileCount + 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.TileIndexOutOfRange, result.Error);
		Assert.Equal((byte)0, tilemap.Map[0, 0]);
	}

	[Fact]
	public async Task UpdateTile_WhenSuccessful_SavesChanges()
	{
		var tilemap = CreateTilemap();
		var repository = new InMemoryTilemapRepository(tilemap);
		var application = new UpdateTileApplication(repository);

		var result = await application.UpdateTile(tilemap.Id, 0, 0, 1);

		Assert.True(result.Success);
		Assert.Equal(1, repository.SaveCount);
	}

	[Fact]
	public async Task UpdateTile_WhenTilemapDoesNotExist_DoesNotSaveChanges()
	{
		var tilemap = CreateTilemap();
		var repository = new InMemoryTilemapRepository(tilemap);
		var application = new UpdateTileApplication(repository);

		var result = await application.UpdateTile(99, 0, 0, 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.TilemapNotFound, result.Error);
		Assert.Equal(0, repository.SaveCount);
	}

	[Fact]
	public async Task UpdateTile_WhenCoordinatesAreOutsideMap_DoesNotSaveChanges()
	{
		var tilemap = CreateTilemap();
		var repository = new InMemoryTilemapRepository(tilemap);
		var application = new UpdateTileApplication(repository);

		var result = await application.UpdateTile(tilemap.Id, 99, 0, 1);

		Assert.False(result.Success);
		Assert.Equal(UpdateTileError.OutOfBounds, result.Error);
		Assert.Equal(0, repository.SaveCount);
	}
}
