using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Text.Json;
using Tilemgr.Application;
using Tilemgr.Infra;
using Tilemgr.Presentation.DTO;
using Tilemgr.Presentation.Export;
using Tilemgr.Presentation.Hubs;
using Tilemgr.Presentation.Swagger;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TilemgrContext")
	?? throw new InvalidOperationException("Connection string 'TilemgrContext' is not configured.");

var uploadsPath = Path.Combine(builder.Environment.ContentRootPath, "uploads");
var tilesetsPath = Path.Combine(uploadsPath, "tilesets");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
	options.AddPolicy("Frontend", policy =>
	{
		policy
			.WithOrigins(allowedOrigins)
			.AllowAnyHeader()
			.AllowAnyMethod()
			.AllowCredentials();
	});
});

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

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
	options.SwaggerDoc("v1", new OpenApiInfo
	{
		Title = "Tilemgr API",
		Version = "v1",
		Description =
			"REST API for creating, browsing, exporting and deleting collaborative tilemaps. " +
			"Realtime tile updates use SignalR over WebSockets at /hubs/tilemaps.",
		License = new OpenApiLicense
		{
			Name = "MIT",
			Url = new Uri("https://opensource.org/licenses/MIT"),
		},
	});

	options.SupportNonNullableReferenceTypes();
	options.OperationFilter<BinaryFileOperationFilter>();

	var xmlDocumentationFiles = new[]
	{
		Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"),
		Path.Combine(AppContext.BaseDirectory, "Domain.xml"),
	};

	foreach (var xmlDocumentationFile in xmlDocumentationFiles.Where(File.Exists))
	{
		options.IncludeXmlComments(xmlDocumentationFile, includeControllerXmlComments: true);
	}
});

var app = builder.Build();

var exportJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

Directory.CreateDirectory(uploadsPath);

app.UseCors("Frontend");

app.UseSwagger();
app.UseSwaggerUI(options =>
{
	options.SwaggerEndpoint("/swagger/v1/swagger.json", "Tilemgr API v1");
	options.RoutePrefix = "swagger";
	options.DocumentTitle = "Tilemgr API";
});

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
})
.WithName("CreateTilemap")
.WithTags("Tilemaps")
.WithSummary("Create a tilemap")
.WithDescription("Uploads a tileset image and creates a new tilemap with an empty map.")
.Accepts<CreateTilemapRequest>("multipart/form-data")
.Produces<TilemapResponse>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.DisableAntiforgery();

app.MapGet("/tilemaps", async (ListTilemapsApplication listTilemaps) =>
{
	var tilemaps = await listTilemaps.GetAll();
	return Results.Ok(tilemaps.Select(TilemapResponse.From).ToList());
})
.WithName("ListTilemaps")
.WithTags("Tilemaps")
.WithSummary("List tilemaps")
.WithDescription("Returns every tilemap, including its title, dimensions and compressed tile data.")
.Produces<IReadOnlyList<TilemapResponse>>(StatusCodes.Status200OK);

app.MapGet("/tilemaps/{id:int}", async (int id, GetTilemapApplication getTilemap) =>
{
	var tilemap = await getTilemap.GetById(id);

	return tilemap is null
		? Results.NotFound()
		: Results.Ok(TilemapResponse.From(tilemap));
})
.WithName("GetTilemap")
.WithTags("Tilemaps")
.WithSummary("Get a tilemap")
.WithDescription("Returns a single tilemap and its tiles encoded as run-length pairs.")
.Produces<TilemapResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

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
})
.WithName("ExportTilemap")
.WithTags("Tilemaps")
.WithSummary("Export a tilemap")
.WithDescription("Downloads the tilemap as a ZIP archive containing the manifest and tileset image.")
.Produces(StatusCodes.Status200OK, contentType: "application/zip")
.Produces(StatusCodes.Status404NotFound)
.WithMetadata(new ZipDownloadResponse());

app.MapDelete("/tilemaps/{id:int}", async (int id, DeleteTilemapApplication deleteTilemap) =>
{
	return await deleteTilemap.DeleteTilemap(id)
		? Results.NoContent()
		: Results.NotFound();
})
.WithName("DeleteTilemap")
.WithTags("Tilemaps")
.WithSummary("Delete a tilemap")
.WithDescription("Deletes a tilemap and its stored tileset image.")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.Run();

static string ToFileName(string title)
{
	var invalid = Path.GetInvalidFileNameChars();
	var sanitized = new string(title.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();

	return string.IsNullOrEmpty(sanitized) ? "tilemap" : sanitized;
}
