using Tilemgr.Domain;

namespace Tilemgr.Application;

/// <summary>
/// Why a tilemap could not be created. Each value maps to a stable API error code,
/// so values must not be renamed once released.
/// </summary>
public enum CreateTilemapError
{
	InvalidTileSize,
	InvalidMapSize,
	InvalidTitle,
	TilesetImageUnreadable,
	TilesetHasNoTiles,
	TilesetHasTooManyTiles,
}

/// <summary>
/// Outcome of <see cref="CreateTilemapApplication.CreateTilemap"/>. Exactly one of
/// <see cref="Tilemap"/> and <see cref="Error"/> is set.
/// </summary>
public sealed record CreateTilemapResult(Tilemap? Tilemap, CreateTilemapError? Error)
{
	public bool IsSuccess => Tilemap is not null;

	public static CreateTilemapResult Success(Tilemap tilemap) => new(tilemap, null);

	public static CreateTilemapResult Failure(CreateTilemapError error) => new(null, error);
}
