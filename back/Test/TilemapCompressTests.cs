using Tilemgr.Domain;

namespace Tilemgr.Test;

public class TilemapCompressTests
{
	private static Tilemap CreateTilemap(byte[,] map) => new()
	{
		Title = "Test tilemap",
		Map = map,
	};

	[Fact]
	public void Compress_EncodesRunsInRowMajorOrderAcrossRows()
	{
		var tilemap = CreateTilemap(new byte[,]
		{
			{ 1, 1, 2 },
			{ 2, 0, 0 },
		});

		var runs = tilemap.Compress();

		Assert.Equal(
			new[]
			{
				new TileRun(2, 1),
				new TileRun(2, 2),
				new TileRun(2, 0),
			},
			runs);
	}

	[Fact]
	public void Compress_WithAlternatingTiles_ProducesSingleTileRuns()
	{
		var tilemap = CreateTilemap(new byte[,]
		{
			{ 1, 2, 1, 2 },
		});

		var runs = tilemap.Compress();

		Assert.Equal(
			new[]
			{
				new TileRun(1, 1),
				new TileRun(1, 2),
				new TileRun(1, 1),
				new TileRun(1, 2),
			},
			runs);
	}

	[Fact]
	public void Compress_WithSingleTile_ProducesOneRun()
	{
		var tilemap = CreateTilemap(new byte[,] { { 5 } });

		Assert.Equal(new[] { new TileRun(1, 5) }, tilemap.Compress());
	}

	[Fact]
	public void Compress_SplitsRunsAtByteMaxValue()
	{
		var map = new byte[1, 300];

		for (var x = 0; x < map.GetLength(1); x++)
		{
			map[0, x] = 7;
		}

		var runs = CreateTilemap(map).Compress();

		Assert.Equal(
			new[]
			{
				new TileRun(byte.MaxValue, 7),
				new TileRun(45, 7),
			},
			runs);
	}

	[Fact]
	public void Compress_WithEmptyMap_ProducesNoRuns()
	{
		var tilemap = CreateTilemap(new byte[0, 0]);

		Assert.Empty(tilemap.Compress());
	}

	[Fact]
	public void Compress_RunCountsAddUpToMapSize()
	{
		var tilemap = CreateTilemap(new byte[,]
		{
			{ 1, 1, 2, 2, 2 },
			{ 0, 0, 0, 1, 2 },
		});

		var runs = tilemap.Compress();

		Assert.Equal(tilemap.Map.Length, runs.Sum(run => run.Count));
	}
}
