namespace Tilemgr.Presentation.Errors;

/// <summary>
/// Stable, machine-readable error codes returned in the <c>code</c> extension of
/// RFC 9457 problem responses. Clients branch on these values, so never rename one;
/// add a new code instead. Human-readable text belongs in <c>detail</c>.
/// </summary>
public static class ApiErrorCodes
{
	// 400 - request validation
	public const string ValidationError = "validation_error";
	public const string InvalidTileSize = "invalid_tile_size";
	public const string InvalidMapSize = "invalid_map_size";
	public const string InvalidTitle = "invalid_title";
	public const string TilesetRequired = "tileset_required";
	public const string TilesetInvalidImage = "tileset_invalid_image";
	public const string TilesetNoTiles = "tileset_no_tiles";
	public const string TilesetTooManyTiles = "tileset_too_many_tiles";

	// 404 - missing resource
	public const string TilemapNotFound = "tilemap_not_found";

	// 500 - server-side failure
	public const string TilemapTilesetMissing = "tilemap_tileset_missing";
	public const string InternalError = "internal_error";

	// SignalR (not HTTP status codes, same stable contract)
	public const string NotJoined = "not_joined";
	public const string TileOutOfBounds = "tile_out_of_bounds";
	public const string TileIndexOutOfRange = "tile_index_out_of_range";
}
