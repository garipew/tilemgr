using Tilemgr.Presentation.DTO;

namespace Tilemgr.Presentation.Hubs;

public interface ITilemapClient
{
	Task TilemapState(TilemapResponse tilemap);
	Task TileUpdated(int x, int y, byte tile);

	/// <summary>
	/// Sent to the caller when a tile change is rejected. <paramref name="code"/> is a
	/// stable <see cref="Errors.ApiErrorCodes"/> value; <paramref name="detail"/> is
	/// human-readable text for display.
	/// </summary>
	Task TileUpdateRejected(string code, int x, int y, string detail);
}
