namespace Tilemgr.Application;

/// <summary>
/// Why a tile update was rejected. Each value maps to a stable API error code,
/// so values must not be renamed once released.
/// </summary>
public enum UpdateTileError
{
	TilemapNotFound,
	OutOfBounds,
	TileIndexOutOfRange,
}

/// <summary>
/// Outcome of <see cref="UpdateTileApplication.UpdateTile"/>.
/// </summary>
public readonly record struct UpdateTileResult(bool Success, UpdateTileError? Error)
{
	public static UpdateTileResult Updated => new(true, null);

	public static UpdateTileResult Failed(UpdateTileError error) => new(false, error);
}
