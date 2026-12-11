using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tilemgr.Application;
using Tilemgr.Domain;
using Tilemgr.Infra;

namespace Tilemgr.Test;

public class UpdateTilePersistenceTests
{
	[Fact]
	public async Task UpdateTile_PersistsMapChanges()
	{
		await using var connection = new SqliteConnection("Data Source=:memory:");
		await connection.OpenAsync();

		var options = new DbContextOptionsBuilder<TilemgrDbContext>()
			.UseSqlite(connection)
			.Options;

		var tilemap = new Tilemap
		{
			Id = 1,
			CreatedAt = DateTime.UtcNow,
			TileWidth = 16,
			TileHeight = 16,
			TileCount = 3,
			Title = "Test tilemap",
			Map = new byte[2, 3],
			TilesetPath = "tileset.png",
		};

		await using (var context = new TilemgrDbContext(options))
		{
			await context.Database.EnsureCreatedAsync();
			context.Tilemaps.Add(tilemap);
			await context.SaveChangesAsync();
		}

		await using (var context = new TilemgrDbContext(options))
		{
			var application = new UpdateTileApplication(new TilemapRepository(context));

			Assert.True((await application.UpdateTile(tilemap.Id, 2, 1, 2)).Success);
		}

		await using (var context = new TilemgrDbContext(options))
		{
			var loaded = await new TilemapRepository(context).GetById(tilemap.Id);

			Assert.NotNull(loaded);
			Assert.Equal((byte)2, loaded.Map[1, 2]);
			Assert.Equal((byte)0, loaded.Map[0, 0]);
		}
	}
}
