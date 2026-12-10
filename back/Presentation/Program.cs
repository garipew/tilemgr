using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Text.Json;
using Tilemgr.Application;
using Tilemgr.Infra;
using Tilemgr.Presentation.DTO;
using Tilemgr.Presentation.Export;
using Tilemgr.Presentation.Hubs;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TilemgrContext")
	?? throw new InvalidOperationException("Connection string 'TilemgrContext' is not configured.");

var uploadsPath = Path.Combine(builder.Environment.ContentRootPath, "uploads");
var tilesetsPath = Path.Combine(uploadsPath, "tilesets");

builder.Services.AddDbContext<TilemgrDbContext>(options =>
	options.UseNpgsql(connectionString));

builder.Services.AddScoped<ITilemapRepository, TilemapRepository>();
builder.Services.AddSingleton<IImageStorage>(_ =>
	new LocalImageStorage(tilesetsPath, "/uploads/tilesets"));
builder.Services.AddScoped<CreateTilemapApplication>();
builder.Services.AddScoped<GetTilemapApplication>();
builder.Services.AddScoped<ListTilemapsApplication>();
builder.Services.AddScoped<ExportTilemapApplication>();
builder.Services.AddScoped<DeleteTilemapApplication>();
builder.Services.AddScoped<UpdateTileApplication>();
builder.Services.AddSignalR();

var app = builder.Build();

var exportJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

Directory.CreateDirectory(uploadsPath);

app.UseStaticFiles(new StaticFileOptions
{
	FileProvider = new PhysicalFileProvider(uploadsPath),
	RequestPath = "/uploads",
});

app.MapHub<TilemapHub>("/hubs/tilemaps");

app.MapPost("/tilemaps", async (
	[FromForm] CreateTilemapRequest request,
	CreateTilemapApplication createTilemap) =>
{
	if (request.Tileset is null || request.Tileset.Length == 0)
	{
		return Results.BadRequest();
	}

	await using var tilesetImage = request.Tileset.OpenReadStream();

	var tilemap = await createTilemap.CreateTilemap(
		request.TileWidth,
		request.TileHeight,
		request.Title,
		request.MapWidth,
		request.MapHeight,
		tilesetImage);

	return tilemap is null
		? Results.BadRequest()
		: Results.Created($"/tilemap/{tilemap.Id}", TilemapResponse.From(tilemap));
}).DisableAntiforgery();

app.MapGet("/tilemaps", async (ListTilemapsApplication listTilemaps) =>
{
	var tilemaps = await listTilemaps.GetAll();
	return Results.Ok(tilemaps.Select(TilemapResponse.From).ToList());
});

app.MapGet("/tilemaps/{id:int}", async (int id, GetTilemapApplication getTilemap) =>
{
	var tilemap = await getTilemap.GetById(id);

	return tilemap is null
		? Results.NotFound()
		: Results.Ok(TilemapResponse.From(tilemap));
});

app.MapGet("/tilemaps/{id:int}/export", async (int id, ExportTilemapApplication exportTilemap) =>
{
	var export = await exportTilemap.ExportTilemap(id);

	if (export is null)
	{
		return Results.NotFound();
	}

	await using var tileset = export.Tileset;

	var manifest = TilemapResponse.From(export.Tilemap) with
	{
		TilesetPath = export.TilesetEntryName,
	};

	var archive = await TilemapArchive.CreateAsync(
		manifest,
		tileset,
		export.TilesetEntryName,
		exportJsonOptions);

	return Results.File(
		archive,
		"application/zip",
		fileDownloadName: $"{ToFileName(export.Tilemap.Title)}.zip");
});

app.MapDelete("/tilemaps/{id:int}", async (int id, DeleteTilemapApplication deleteTilemap) =>
{
	return await deleteTilemap.DeleteTilemap(id)
		? Results.NoContent()
		: Results.NotFound();
});

app.MapPost("/tilemaps/{id:int}", async (
	int id,
	UpdateTileRequest request,
	UpdateTileApplication updateTile,
	GetTilemapApplication getTilemap) =>
{
	if (await updateTile.UpdateTile(id, request.X, request.Y, request.Tile))
	{
		return Results.NoContent();
	}

	return await getTilemap.GetById(id) is null
		? Results.NotFound()
		: Results.BadRequest();
});

app.Run();

static string ToFileName(string title)
{
	var invalid = Path.GetInvalidFileNameChars();
	var sanitized = new string(title.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();

	return string.IsNullOrEmpty(sanitized) ? "tilemap" : sanitized;
}
