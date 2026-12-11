using Tilemgr.Domain;

namespace Tilemgr.Application;

/// <summary>
/// Everything needed to build a standalone export archive. <see cref="Tileset"/> is owned by
/// the caller and must be disposed. <see cref="TilesetEntryName"/> is the name the tileset
/// must use inside the archive, which is also the value the exported manifest should reference.
/// </summary>
public sealed record TilemapExport(
	Tilemap Tilemap,
	Stream Tileset,
	string TilesetEntryName);
