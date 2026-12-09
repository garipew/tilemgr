namespace Tilemgr.Presentation.DTO;

public sealed record CreateTilemapRequest(
	int TileWidth,
	int TileHeight,
	string Title,
	int MapWidth,
	int MapHeight,
	IFormFile? Tileset);
