namespace Tilemgr.Application;

/// <summary>
/// Thrown when a tilemap references a tileset that no longer exists in storage.
/// This indicates server-side data corruption, not a bad client request.
/// </summary>
public sealed class TilesetMissingException(string tilesetPath, int tilemapId)
	: Exception($"Tileset '{tilesetPath}' for tilemap {tilemapId} could not be found.");
