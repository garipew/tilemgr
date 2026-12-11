using System.IO.Compression;
using System.Text.Json;
using Tilemgr.Presentation.DTO;

namespace Tilemgr.Presentation.Export;

public static class TilemapArchive
{
	public const string ManifestEntryName = "tilemap.json";

	public static async Task<byte[]> CreateAsync(
		TilemapResponse tilemap,
		Stream tileset,
		string tilesetEntryName,
		JsonSerializerOptions jsonOptions)
	{
		using var archiveStream = new MemoryStream();

		using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true))
		{
			var manifest = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);

			await using (var manifestStream = manifest.Open())
			{
				await JsonSerializer.SerializeAsync(manifestStream, tilemap, jsonOptions);
			}

			// The tileset is already compressed, so deflating it again only wastes CPU.
			var tilesetFile = archive.CreateEntry(tilesetEntryName, CompressionLevel.NoCompression);

			await using var tilesetStream = tilesetFile.Open();
			await tileset.CopyToAsync(tilesetStream);
		}

		return archiveStream.ToArray();
	}
}
