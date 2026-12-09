using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public class DeleteTilemapApplicationTests
{
	private static Tilemap CreateTilemap(int id, string tilesetPath = "tileset.png") => new()
	{
		Id = id,
		CreatedAt = DateTime.UtcNow,
		TileWidth = 16,
		TileHeight = 16,
		TileCount = 3,
		Title = "Test tilemap",
		TilesetPath = tilesetPath,
		Map = new byte[2, 3],
	};

	[Fact]
	public async Task DeleteTilemap_WithExistingId_RemovesTilemapAndTileset()
	{
		var storage = new InMemoryImageStorage();
		var stored = await storage.Save(new MemoryStream([1, 2, 3, 4]));
		Assert.NotNull(stored);

		var tilemap = CreateTilemap(id: 1, stored.Location);
		var repository = new InMemoryTilemapRepository(tilemap);
		var application = new DeleteTilemapApplication(repository, storage);

		var result = await application.DeleteTilemap(1);

		Assert.True(result);
		Assert.Equal(0, repository.Count);
		Assert.Equal(1, repository.SaveCount);
		Assert.Equal(1, storage.DeleteCount);
		Assert.Equal(tilemap.TilesetPath, storage.LastDeletedPath);
	}

	[Fact]
	public async Task DeleteTilemap_WithUnknownId_ReturnsFalseAndDeletesNothing()
	{
		var storage = new InMemoryImageStorage();
		var repository = new InMemoryTilemapRepository(CreateTilemap(id: 1));
		var application = new DeleteTilemapApplication(repository, storage);

		var result = await application.DeleteTilemap(99);

		Assert.False(result);
		Assert.Equal(1, repository.Count);
		Assert.Equal(0, repository.SaveCount);
		Assert.Equal(0, storage.DeleteCount);
	}

	[Fact]
	public async Task DeleteTilemap_OnlyRemovesTheRequestedTilemap()
	{
		var storage = new InMemoryImageStorage();
		var first = CreateTilemap(id: 1);
		var second = CreateTilemap(id: 2);
		var repository = new InMemoryTilemapRepository(first, second);
		var application = new DeleteTilemapApplication(repository, storage);

		Assert.True(await application.DeleteTilemap(2));

		Assert.Equal(1, repository.Count);
		Assert.Same(first, await repository.GetById(1));
		Assert.Null(await repository.GetById(2));
	}

	[Fact]
	public async Task DeleteTilemap_WhenTilesetFileIsAlreadyGone_StillRemovesTheRow()
	{
		var storage = new InMemoryImageStorage();
		var repository = new InMemoryTilemapRepository(CreateTilemap(id: 1));
		var application = new DeleteTilemapApplication(repository, storage);

		var result = await application.DeleteTilemap(1);

		Assert.True(result);
		Assert.Equal(0, repository.Count);
		Assert.Equal(1, repository.SaveCount);
	}
}
