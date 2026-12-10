using Tilemgr.Presentation.DTO;

namespace Tilemgr.Presentation.Hubs;

public interface ITilemapClient
{
	Task TilemapState(TilemapResponse tilemap);
	Task TileUpdated(int x, int y, byte tile);
}
