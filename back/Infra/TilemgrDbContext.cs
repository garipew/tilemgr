using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Tilemgr.Domain;

namespace Tilemgr.Infra;

public class TilemgrDbContext(DbContextOptions<TilemgrDbContext> options) : DbContext(options)
{
	public DbSet<Tilemap> Tilemaps => Set<Tilemap>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Tilemap>(entity =>
		{
			entity.HasKey(t => t.Id);
			entity.Property(t => t.Title).IsRequired();
			entity.Property(t => t.TilesetPath).IsRequired();
			entity.Property(t => t.Map)
				.HasConversion(
					map => SerializeMap(map),
					json => DeserializeMap(json))
				.Metadata.SetValueComparer(new ValueComparer<byte[,]>(
					(left, right) => MapsEqual(left, right),
					map => GetMapHashCode(map),
					map => CloneMap(map)));
		});

		base.OnModelCreating(modelBuilder);
	}

	private static string SerializeMap(byte[,] map)
	{
		var rows = new int[map.GetLength(0)][];

		for (var y = 0; y < map.GetLength(0); y++)
		{
			rows[y] = new int[map.GetLength(1)];

			for (var x = 0; x < map.GetLength(1); x++)
			{
				rows[y][x] = map[y, x];
			}
		}

		return JsonSerializer.Serialize(rows);
	}

	private static byte[,] DeserializeMap(string json)
	{
		var rows = JsonSerializer.Deserialize<int[][]>(json) ?? [];

		if (rows.Length == 0)
		{
			return new byte[0, 0];
		}

		var map = new byte[rows.Length, rows[0].Length];

		for (var y = 0; y < rows.Length; y++)
		{
			for (var x = 0; x < rows[y].Length; x++)
			{
				map[y, x] = (byte)rows[y][x];
			}
		}

		return map;
	}

	private static bool MapsEqual(byte[,]? left, byte[,]? right)
	{
		if (left is null || right is null)
		{
			return ReferenceEquals(left, right);
		}

		if (left.GetLength(0) != right.GetLength(0) || left.GetLength(1) != right.GetLength(1))
		{
			return false;
		}

		for (var y = 0; y < left.GetLength(0); y++)
		{
			for (var x = 0; x < left.GetLength(1); x++)
			{
				if (left[y, x] != right[y, x])
				{
					return false;
				}
			}
		}

		return true;
	}

	private static int GetMapHashCode(byte[,] map)
	{
		if (map is null)
		{
			return 0;
		}

		var hash = new HashCode();
		hash.Add(map.GetLength(0));
		hash.Add(map.GetLength(1));

		foreach (var tile in map)
		{
			hash.Add(tile);
		}

		return hash.ToHashCode();
	}

	private static byte[,] CloneMap(byte[,] map) => (byte[,])map.Clone();
}
