using Microsoft.EntityFrameworkCore;
using Tilemgr.Application;
using Tilemgr.Infra;
using Tilemgr.Presentation.DTO;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TilemgrContext")
	?? throw new InvalidOperationException("Connection string 'TilemgrContext' is not configured.");

builder.Services.AddDbContext<TilemgrDbContext>(options =>
	options.UseNpgsql(connectionString));

builder.Services.AddScoped<ITilemapRepository, TilemapRepository>();
builder.Services.AddScoped<CreateTilemapApplication>();
builder.Services.AddScoped<GetTilemapApplication>();
builder.Services.AddScoped<ListTilemapsApplication>();
builder.Services.AddScoped<UpdateTileApplication>();

var app = builder.Build();

app.MapPost("/tilemaps", async (CreateTilemapRequest request, CreateTilemapApplication createTilemap) =>
{
	var tilemap = await createTilemap.CreateTilemap(
		request.TileWidth,
		request.TileHeight,
		request.TileCount,
		request.Title,
		request.MapWidth,
		request.MapHeight,
		request.TilesetPath);

	return tilemap is null
		? Results.BadRequest()
		: Results.Created($"/tilemap/{tilemap.Id}", TilemapResponse.From(tilemap));

app.MapGet("/tilemaps", async (ListTilemapsApplication listTilemaps) =>
{
	var tilemaps = await listTilemaps.GetAll();
	return Results.Ok(tilemaps.Select(TilemapSummaryResponse.From));
});

app.MapGet("/tilemaps/{id:int}", async (int id, GetTilemapApplication getTilemap) =>
{
	var tilemap = await getTilemap.GetById(id);

	return tilemap is null
		? Results.NotFound()
		: Results.Ok(TilemapResponse.From(tilemap));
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
