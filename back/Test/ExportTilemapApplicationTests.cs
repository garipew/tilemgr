using Tilemgr.Application;
using Tilemgr.Domain;

namespace Tilemgr.Test;

public class ExportTilemapApplicationTests
{
	private static Tilemap CreateTilemap(int id) => new()
	{
		Id = id,
		CreatedAt = DateTime.UtcNow,
		TileWidth = 16,
		TileHeight = 16,
		TileCount = 3,
		Title = "Test tilemap",
		TilesetPath = "tileset.png",
		Map = new byte[,]
		{
			{ 1, 1, 2 },
			{ 2, 0, 0 },
		},
	};

	[Fact]
	public async Task ExportTilemap_WithExistingId_ReturnsRunsAndMapDimensions()
	{
		var tilemap = CreateTilemap(id: 1);
		var application = new ExportTilemapApplication(new InMemoryTilemapRepository(tilemap));

		var export = await application.ExportTilemap(1);

		Assert.NotNull(export);
		Assert.Equal("Test tilemap", export.Title);
		Assert.Equal(3, export.MapWidth);
		Assert.Equal(2, export.MapHeight);
		Assert.Equal(
			new[]
			{
				new TileRun(2, 1),
				new TileRun(2, 2),
				new TileRun(2, 0),
			},
			export.Runs);
	}

	[Fact]
	public async Task ExportTilemap_WithUnknownId_ReturnsNull()
	{
		var application = new ExportTilemapApplication(
			new InMemoryTilemapRepository(CreateTilemap(id: 1)));

		Assert.Null(await application.ExportTilemap(99));
	}
}
