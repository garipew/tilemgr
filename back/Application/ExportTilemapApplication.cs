namespace Tilemgr.Application;

public class ExportTilemapApplication(ITilemapRepository repo, IImageStorage imgStorage)
{
	/// <summary>
	/// Loads the tilemap and its tileset. Returns null when the tilemap does not exist.
	/// Throws <see cref="InvalidOperationException"/> when the referenced tileset is missing,
	/// because an export is either complete or an error: never a partial archive.
	/// </summary>
	public async Task<TilemapExport?> ExportTilemap(int id)
	{
		var tilemap = await repo.GetById(id);

		if (tilemap is null)
		{
			return null;
		}

		var tileset = await imgStorage.OpenRead(tilemap.TilesetPath);

		if (tileset is null)
		{
			throw new InvalidOperationException(
				$"Tileset '{tilemap.TilesetPath}' for tilemap {tilemap.Id} could not be found.");
		}

		var extension = Path.GetExtension(tilemap.TilesetPath);
		var tilesetEntryName = string.IsNullOrEmpty(extension)
			? "tileset.png"
			: $"tileset{extension}";

		return new TilemapExport(tilemap, tileset, tilesetEntryName);
	}
}
