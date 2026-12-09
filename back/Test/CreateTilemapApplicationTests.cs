using Tilemgr.Application;

namespace Tilemgr.Test;

public class CreateTilemapApplicationTests
{
	private static CreateTilemapApplication CreateApplication(
		out InMemoryTilemapRepository repository,
		out InMemoryImageStorage fileStorage,
		int imageWidth = 64,
		int imageHeight = 64,
		bool acceptsImage = true)
	{
		repository = new InMemoryTilemapRepository();
		fileStorage = new InMemoryImageStorage(imageWidth, imageHeight, acceptsImage);
		return new CreateTilemapApplication(repository, fileStorage);
	}

	private static Stream Tileset() => new MemoryStream([1, 2, 3, 4]);

	[Fact]
	public async Task CreateTilemap_WithValidData_AddsAndSavesTilemap()
	{
		var application = CreateApplication(out var repository, out var fileStorage);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			3,
			2,
			Tileset());

		Assert.NotNull(tilemap);
		Assert.True(tilemap.Id > 0);
		Assert.Equal("Test tilemap", tilemap.Title);
		Assert.Equal(16, tilemap.TileWidth);
		Assert.Equal(16, tilemap.TileHeight);
		Assert.Equal(16, tilemap.TileCount);
		Assert.Equal(fileStorage.LastSavedPath, tilemap.TilesetPath);
		Assert.True(fileStorage.Files.ContainsKey(tilemap.TilesetPath));
		Assert.NotEqual(default, tilemap.CreatedAt);
		Assert.Equal(1, repository.Count);
		Assert.Equal(1, repository.SaveCount);
		Assert.Equal(1, fileStorage.SaveCount);
		Assert.Same(tilemap, await repository.GetById(tilemap.Id));
	}

	[Fact]
	public async Task CreateTilemap_GeneratesEmptyMapWithRequestedDimensions()
	{
		var application = CreateApplication(out _, out _);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			3,
			2,
			Tileset());

		Assert.NotNull(tilemap);
		Assert.Equal(2, tilemap.Map.GetLength(0));
		Assert.Equal(3, tilemap.Map.GetLength(1));
		Assert.All(tilemap.Map.Cast<byte>(), tile => Assert.Equal((byte)0, tile));
	}

	[Fact]
	public async Task CreateTilemap_AssignsCreatedAt()
	{
		var application = CreateApplication(out _, out _);
		var before = DateTime.UtcNow;

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.NotNull(tilemap);
		Assert.InRange(tilemap.CreatedAt, before, DateTime.UtcNow);
	}

	[Theory]
	[InlineData(64, 64, 16, 16, 16)]
	[InlineData(128, 128, 16, 16, 64)]
	[InlineData(64, 32, 16, 16, 8)]
	[InlineData(64, 64, 32, 32, 4)]
	public async Task CreateTilemap_DerivesTileCountFromTilesetDimensions(
		int imageWidth,
		int imageHeight,
		int tileWidth,
		int tileHeight,
		int expectedTileCount)
	{
		var application = CreateApplication(
			out _,
			out _,
			imageWidth,
			imageHeight);

		var tilemap = await application.CreateTilemap(
			tileWidth,
			tileHeight,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.NotNull(tilemap);
		Assert.Equal(expectedTileCount, tilemap.TileCount);
	}

	[Theory]
	[InlineData(0, 16)]
	[InlineData(-1, 16)]
	[InlineData(16, 0)]
	[InlineData(16, -1)]
	public async Task CreateTilemap_WithInvalidTileSettings_ReturnsNull(
		int tileWidth,
		int tileHeight)
	{
		var application = CreateApplication(out var repository, out var fileStorage);

		var tilemap = await application.CreateTilemap(
			tileWidth,
			tileHeight,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(0, fileStorage.SaveCount);
	}

	[Theory]
	[InlineData(0, 2)]
	[InlineData(-1, 2)]
	[InlineData(2, 0)]
	[InlineData(2, -1)]
	public async Task CreateTilemap_WithInvalidMapDimensions_ReturnsNull(int mapWidth, int mapHeight)
	{
		var application = CreateApplication(out var repository, out var fileStorage);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			mapWidth,
			mapHeight,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(0, fileStorage.SaveCount);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public async Task CreateTilemap_WithInvalidTitle_ReturnsNull(string title)
	{
		var application = CreateApplication(out var repository, out var fileStorage);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			title,
			2,
			2,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(0, fileStorage.SaveCount);
	}

	[Fact]
	public async Task CreateTilemap_WhenTilesetCannotBeStored_ReturnsNull()
	{
		var application = CreateApplication(out var repository, out var fileStorage, acceptsImage: false);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(1, fileStorage.SaveCount);
	}

	[Fact]
	public async Task CreateTilemap_WhenTilesetHasNoTiles_DeletesImageAndReturnsNull()
	{
		var application = CreateApplication(
			out var repository,
			out var fileStorage,
			imageWidth: 8,
			imageHeight: 8);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(1, fileStorage.SaveCount);
		Assert.Equal(1, fileStorage.DeleteCount);
		Assert.Equal(fileStorage.LastSavedPath, fileStorage.LastDeletedPath);
	}

	[Fact]
	public async Task CreateTilemap_WhenTilesetHasTooManyTiles_DeletesImageAndReturnsNull()
	{
		var application = CreateApplication(
			out var repository,
			out var fileStorage,
			imageWidth: 1024,
			imageHeight: 1024);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.Null(tilemap);
		Assert.Equal(0, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(1, fileStorage.SaveCount);
		Assert.Equal(1, fileStorage.DeleteCount);
	}

	[Fact]
	public async Task CreateTilemap_WithMaximumTileCount_Succeeds()
	{
		var application = CreateApplication(
			out _,
			out _,
			imageWidth: 255 * 16,
			imageHeight: 16);

		var tilemap = await application.CreateTilemap(
			16,
			16,
			"Test tilemap",
			2,
			2,
			Tileset());

		Assert.NotNull(tilemap);
		Assert.Equal(byte.MaxValue, tilemap.TileCount);
	}
}
