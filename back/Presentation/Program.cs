using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Text.Json;
using Tilemgr.Application;
using Tilemgr.Infra;
using Tilemgr.Presentation.DTO;
using Tilemgr.Presentation.Errors;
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

builder.Services.AddProblemDetails(options =>
{
	options.CustomizeProblemDetails = context =>
	{
		// Framework-generated failures (unhandled exceptions, binding errors, status
		// code pages) bypass the endpoint helpers, so tag them here too.
		if (context.ProblemDetails.Status is >= 500)
		{
			context.ProblemDetails.Extensions.TryAdd("code", ApiErrorCodes.InternalError);
		}
		else if (context.ProblemDetails.Status == 400)
		{
			context.ProblemDetails.Extensions.TryAdd("code", ApiErrorCodes.ValidationError);
		}
	};
});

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

app.UseExceptionHandler();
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
	if (ValidateCreateTilemap(request) is { Count: > 0 } errors)
	{
		return ApiProblem.Validation(errors);
	}

	if (request.Tileset is null || request.Tileset.Length == 0)
	{
		return ApiProblem.Create(
			StatusCodes.Status400BadRequest,
			ApiErrorCodes.TilesetRequired,
			"Tileset required",
			"A tileset PNG image is required.");
	}

	await using var tilesetImage = request.Tileset.OpenReadStream();

	var result = await createTilemap.CreateTilemap(
		request.TileWidth,
		request.TileHeight,
		request.Title,
		request.MapWidth,
		request.MapHeight,
		tilesetImage);

	return result.IsSuccess
		? Results.Created($"/tilemaps/{result.Tilemap!.Id}", TilemapResponse.From(result.Tilemap))
		: CreateTilemapProblem(result.Error!.Value);
})
.WithName("CreateTilemap")
.WithTags("Tilemaps")
.WithSummary("Create a tilemap")
.WithDescription("Uploads a tileset image and creates a new tilemap with an empty map.")
.Accepts<CreateTilemapRequest>("multipart/form-data")
.Produces<TilemapResponse>(StatusCodes.Status201Created)
.ProducesProblem(StatusCodes.Status400BadRequest)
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
		? TilemapNotFound(id)
		: Results.Ok(TilemapResponse.From(tilemap));
})
.WithName("GetTilemap")
.WithTags("Tilemaps")
.WithSummary("Get a tilemap")
.WithDescription("Returns a single tilemap and its tiles encoded as run-length pairs.")
.Produces<TilemapResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status404NotFound);

app.MapGet("/tilemaps/{id:int}/export", async (
	int id,
	ExportTilemapApplication exportTilemap,
	ILogger<Program> logger) =>
{
	TilemapExport? export;

	try
	{
		export = await exportTilemap.ExportTilemap(id);
	}
	catch (TilesetMissingException exception)
	{
		logger.LogError(exception, "Export of tilemap {TilemapId} failed: tileset is missing.", id);

		return ApiProblem.Create(
			StatusCodes.Status500InternalServerError,
			ApiErrorCodes.TilemapTilesetMissing,
			"Tileset unavailable",
			"The stored tileset image for this tilemap is missing.");
	}

	if (export is null)
	{
		return TilemapNotFound(id);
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
.ProducesProblem(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status500InternalServerError)
.WithMetadata(new ZipDownloadResponse());

app.MapDelete("/tilemaps/{id:int}", async (int id, DeleteTilemapApplication deleteTilemap) =>
{
	return await deleteTilemap.DeleteTilemap(id)
		? Results.NoContent()
		: TilemapNotFound(id);
})
.WithName("DeleteTilemap")
.WithTags("Tilemaps")
.WithSummary("Delete a tilemap")
.WithDescription("Deletes a tilemap and its stored tileset image.")
.Produces(StatusCodes.Status204NoContent)
.ProducesProblem(StatusCodes.Status404NotFound);

app.Run();

static IResult TilemapNotFound(int id) =>
	ApiProblem.Create(
		StatusCodes.Status404NotFound,
		ApiErrorCodes.TilemapNotFound,
		"Tilemap not found",
		$"Tilemap {id} does not exist.");

static IResult CreateTilemapProblem(CreateTilemapError error) => error switch
{
	CreateTilemapError.InvalidTileSize => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.InvalidTileSize,
		"Invalid tile size",
		"Tile width and height must be greater than zero."),
	CreateTilemapError.InvalidMapSize => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.InvalidMapSize,
		"Invalid map size",
		"Map width and height must be greater than zero."),
	CreateTilemapError.InvalidTitle => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.InvalidTitle,
		"Invalid title",
		"Title must contain at least one non-whitespace character."),
	CreateTilemapError.TilesetImageUnreadable => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.TilesetInvalidImage,
		"Invalid tileset image",
		"The tileset must be a valid PNG image."),
	CreateTilemapError.TilesetHasNoTiles => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.TilesetNoTiles,
		"Tileset has no tiles",
		"The tileset image is too small for the requested tile size."),
	CreateTilemapError.TilesetHasTooManyTiles => ApiProblem.Create(
		StatusCodes.Status400BadRequest,
		ApiErrorCodes.TilesetTooManyTiles,
		"Tileset has too many tiles",
		$"The tileset contains more than {byte.MaxValue} tiles. Use a smaller image or larger tiles."),
	_ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
};

static Dictionary<string, string[]> ValidateCreateTilemap(CreateTilemapRequest request)
{
	var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

	if (request.TileWidth <= 0)
	{
		errors["tileWidth"] = ["Tile width must be greater than zero."];
	}

	if (request.TileHeight <= 0)
	{
		errors["tileHeight"] = ["Tile height must be greater than zero."];
	}

	if (request.MapWidth <= 0)
	{
		errors["mapWidth"] = ["Map width must be greater than zero."];
	}

	if (request.MapHeight <= 0)
	{
		errors["mapHeight"] = ["Map height must be greater than zero."];
	}

	if (string.IsNullOrWhiteSpace(request.Title))
	{
		errors["title"] = ["Title is required."];
	}
	else if (request.Title.Length > 200)
	{
		errors["title"] = ["Title must be 200 characters or fewer."];
	}

	return errors;
}

static string ToFileName(string title)
{
	var invalid = Path.GetInvalidFileNameChars();
	var sanitized = new string(title.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();

	return string.IsNullOrEmpty(sanitized) ? "tilemap" : sanitized;
}
