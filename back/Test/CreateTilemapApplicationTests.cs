using Tilemgr.Application;

namespace Tilemgr.Test;

public class CreateTilemapApplicationTests
{
	private static CreateTilemapApplication CreateApplication(out InMemoryTilemapRepository repository)
	{
		repository = new InMemoryTilemapRepository();
		return new CreateTilemapApplication(repository);
	}

	[Fact]
	public async Task CreateTilemap_WithValidData_AddsAndSavesTilemap()
	{
		var application = CreateApplication(out var repository);

		var tilemap = await application.CreateTilemap(16, 16, 3, "Test tilemap", 3, 2, "tileset.png");

		Assert.NotNull(tilemap);
		Assert.True(tilemap.Id > 0);
		Assert.Equal("Test tilemap", tilemap.Title);
		Assert.Equal(16, tilemap.TileWidth);
		Assert.Equal(16, tilemap.TileHeight);
		Assert.Equal(3, tilemap.TileCount);
		Assert.Equal("tileset.png", tilemap.TilesetPath);
		Assert.NotEqual(default, tilemap.CreatedAt);
		Assert.Equal(1, repository.Count);
		Assert.Equal(1, repository.SaveCount);
		Assert.Same(tilemap, await repository.GetById(tilemap.Id));
	}

	[Fact]
	public async Task CreateTilemap_GeneratesEmptyMapWithRequestedDimensions()
	{
		var application = CreateApplication(out _);

		var tilemap = await application.CreateTilemap(16, 16, 3, "Test tilemap", 3, 2, "tileset.png");

		Assert.NotNull(tilemap);
		Assert.Equal(2, tilemap.Map.GetLength(0));
		Assert.Equal(3, tilemap.Map.GetLength(1));
		Assert.All(tilemap.Map.Cast<byte>(), tile => Assert.Equal((byte)0, tile));
	}

	[Fact]
	public async Task CreateTilemap_AssignsCreatedAt()
	{
		var application = CreateApplication(out _);
		var before = DateTime.UtcNow;

		var tilemap = await application.CreateTilemap(16, 16, 1, "Test tilemap", 2, 2, "tileset.png");

		Assert.NotNull(tilemap);
		Assert.InRange(tilemap.CreatedAt, before, DateTime.UtcNow);
	}

	[Theory]
	[InlineData(0, 16, 1)]
	[InlineData(-1, 16, 1)]
	[InlineData(16, 0, 1)]
	[InlineData(16, -1, 1)]
	[InlineData(16, 16, -1)]
	[InlineData(16, 16, 256)]
	public async Task CreateTilemap_WithInvalidTileSettings_ReturnsNull(
		int tileWidth,
		int tileHeight,
		int tileCount)
	{
		var application = CreateApplication(out var repository);

		var tilemap = await application.CreateTilemap(
			tileWidth,
			tileHeight,
			tileCount,
			"Test tilemap",
			2,
			2,
			"tileset.png");

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
	}

	[Theory]
	[InlineData(0, 2)]
	[InlineData(-1, 2)]
	[InlineData(2, 0)]
	[InlineData(2, -1)]
	public async Task CreateTilemap_WithInvalidMapDimensions_ReturnsNull(int mapWidth, int mapHeight)
	{
		var application = CreateApplication(out var repository);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			1,
			"Test tilemap",
			mapWidth,
			mapHeight,
			"tileset.png");

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public async Task CreateTilemap_WithInvalidTitle_ReturnsNull(string title)
	{
		var application = CreateApplication(out var repository);

		var tilemap = await application.CreateTilemap(16, 16, 1, title, 2, 2, "tileset.png");

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
	}

	[Fact]
	public async Task CreateTilemap_WithInvalidTilesetPath_ReturnsNull()
	{
		var application = CreateApplication(out var repository);

		var tilemap = await application.CreateTilemap(16, 16, 1, "Test tilemap", 2, 2, " ");

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
	}
}
