using System.Buffers.Binary;
using Tilemgr.Infra;

namespace Tilemgr.Test;

public class LocalImageStorageTests
{
	private static string CreateTempRoot() =>
		Path.Combine(Path.GetTempPath(), "tilemgr-tests", Guid.NewGuid().ToString("N"));

	private static byte[] CreatePngHeader(int width, int height)
	{
		var header = new byte[24];

		byte[] signature = [137, 80, 78, 71, 13, 10, 26, 10];
		signature.CopyTo(header, 0);

		header[8] = 0;
		header[9] = 0;
		header[10] = 0;
		header[11] = 13;
		"IHDR"u8.CopyTo(header.AsSpan(12, 4));

		BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(16, 4), width);
		BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(20, 4), height);

		return header;
	}

	[Fact]
	public async Task Save_StoresFileAndReturnsLocationAndDimensions()
	{
		var root = CreateTempRoot();

		try
		{
			var storage = new LocalImageStorage(root, "/uploads/tilesets");
			var content = CreatePngHeader(128, 64);

			var stored = await storage.Save(new MemoryStream(content));

			Assert.NotNull(stored);
			Assert.Equal(128, stored.Width);
			Assert.Equal(64, stored.Height);
			Assert.StartsWith("/uploads/tilesets/", stored.Location);
			Assert.EndsWith(".png", stored.Location);

			var fullPath = Path.Combine(root, Path.GetFileName(stored.Location));
			Assert.True(File.Exists(fullPath));
			Assert.Equal(content, await File.ReadAllBytesAsync(fullPath));

			await using var saved = await storage.OpenRead(stored.Location);
			Assert.NotNull(saved);

			using var buffer = new MemoryStream();
			await saved.CopyToAsync(buffer);
			Assert.Equal(content, buffer.ToArray());

			await storage.Delete(stored.Location);
			Assert.False(File.Exists(fullPath));
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}

	[Fact]
	public async Task Save_GeneratesUniqueLocations()
	{
		var root = CreateTempRoot();

		try
		{
			var storage = new LocalImageStorage(root, "/uploads/tilesets");
			var content = CreatePngHeader(16, 16);

			var first = await storage.Save(new MemoryStream(content));
			var second = await storage.Save(new MemoryStream(content));

			Assert.NotNull(first);
			Assert.NotNull(second);
			Assert.NotEqual(first.Location, second.Location);
			Assert.True(File.Exists(Path.Combine(root, Path.GetFileName(first.Location))));
			Assert.True(File.Exists(Path.Combine(root, Path.GetFileName(second.Location))));
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}

	[Fact]
	public async Task Save_WithNonPngContent_ReturnsNullAndRemovesFile()
	{
		var root = CreateTempRoot();

		try
		{
			var storage = new LocalImageStorage(root, "/uploads/tilesets");

			var stored = await storage.Save(new MemoryStream(new byte[64]));

			Assert.Null(stored);
			Assert.True(Directory.Exists(root));
			Assert.Empty(Directory.GetFiles(root));
		}
		finally
		{
			if (Directory.Exists(root))
			{
				Directory.Delete(root, recursive: true);
			}
		}
	}
}
