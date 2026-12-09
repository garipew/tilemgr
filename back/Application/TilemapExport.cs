using Tilemgr.Domain;

namespace Tilemgr.Application;

public sealed record TilemapExport(
	string Title,
	int MapWidth,
	int MapHeight,
	IReadOnlyList<TileRun> Runs);
