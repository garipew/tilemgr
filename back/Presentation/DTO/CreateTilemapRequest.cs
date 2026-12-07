namespace Tilemgr.Presentation.DTO;

public sealed record CreateTilemapRequest(
	int TileWidth,
	int TileHeight,
	int TileCount,
	string Title,
	int MapWidth,
	int MapHeight,
	string TilesetPath);
