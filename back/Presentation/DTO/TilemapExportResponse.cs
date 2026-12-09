using Tilemgr.Application;

namespace Tilemgr.Presentation.DTO;

public sealed record TileRunResponse(int Count, int Tile);

public sealed record TilemapExportResponse(
	int MapWidth,
	int MapHeight,
	IReadOnlyList<TileRunResponse> Map)
{
	public static TilemapExportResponse From(TilemapExport export) =>
		new(
			export.MapWidth,
			export.MapHeight,
			export.Runs.Select(run => new TileRunResponse(run.Count, run.Tile)).ToList());
}
