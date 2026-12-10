using System.ComponentModel.DataAnnotations;

namespace Tilemgr.Presentation.DTO;

/// <summary>
/// Form payload used to create a new tilemap.
/// </summary>
/// <param name="TileWidth">Width of a single tile in pixels.</param>
/// <param name="TileHeight">Height of a single tile in pixels.</param>
/// <param name="Title">Human-readable name of the tilemap.</param>
/// <param name="MapWidth">Number of tile columns in the map.</param>
/// <param name="MapHeight">Number of tile rows in the map.</param>
/// <param name="Tileset">Tileset image used by the map. Required.</param>
public sealed record CreateTilemapRequest(
	[property: Range(1, int.MaxValue)] int TileWidth,
	[property: Range(1, int.MaxValue)] int TileHeight,
	[property: Required, StringLength(200, MinimumLength = 1)] string Title,
	[property: Range(1, int.MaxValue)] int MapWidth,
	[property: Range(1, int.MaxValue)] int MapHeight,
	[property: Required] IFormFile? Tileset);
