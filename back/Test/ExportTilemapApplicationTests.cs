using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public class ExportTilemapApplicationTests
{
	private static Tilemap CreateTilemap(int id, string tilesetPath) => new()
	{
		Id = id,
		CreatedAt = DateTime.UtcNow,
		TileWidth = 16,
		TileHeight = 16,
		TileCount = 3,
		Title = "Test tilemap",
		TilesetPath = tilesetPath,
		Map = new byte[,]
		{
			{ 1, 1, 2 },
			{ 2, 0, 0 },
		},
	};

	private static async Task<InMemoryImageStorage> StorageWithTileset(byte[] content)
	{
		var storage = new InMemoryImageStorage();
		await storage.Save(new MemoryStream(content));
		return storage;
	}

	[Fact]
	public async Task ExportTilemap_WithExistingTilemapAndTileset_ReturnsTilesetAndEntryName()
	{
		var content = new byte[] { 1, 2, 3, 4 };
		var storage = await StorageWithTileset(content);
		var tilemap = CreateTilemap(1, storage.LastSavedPath!);
		var application = new ExportTilemapApplication(
			new InMemoryTilemapRepository(tilemap),
			storage);

		var export = await application.ExportTilemap(1);

		Assert.NotNull(export);
		Assert.Same(tilemap, export.Tilemap);
		Assert.Equal("tileset.png", export.TilesetEntryName);
		Assert.Equal(tilemap.TilesetPath, storage.LastOpenedPath);

		await using var tileset = export.Tileset;

		using var buffer = new MemoryStream();
		await tileset.CopyToAsync(buffer);
		Assert.Equal(content, buffer.ToArray());
	}

	[Fact]
	public async Task ExportTilemap_WithUnknownId_ReturnsNullAndDoesNotOpenTileset()
	{
		var storage = await StorageWithTileset([1, 2, 3, 4]);
		var application = new ExportTilemapApplication(
			new InMemoryTilemapRepository(CreateTilemap(1, storage.LastSavedPath!)),
			storage);

		Assert.Null(await application.ExportTilemap(99));
		Assert.Equal(0, storage.OpenReadCount);
	}

	[Fact]
	public async Task ExportTilemap_WhenTilesetIsMissing_ThrowsTilesetMissingException()
	{
		var storage = new InMemoryImageStorage();
		var application = new ExportTilemapApplication(
			new InMemoryTilemapRepository(CreateTilemap(1, "/uploads/tilesets/missing.png")),
			storage);

		await Assert.ThrowsAsync<TilesetMissingException>(
			() => application.ExportTilemap(1));
	}
}
