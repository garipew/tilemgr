using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Tilemgr.Presentation.Swagger;

/// <summary>
/// Marks an endpoint whose 200 response is a ZIP archive.
/// </summary>
public sealed class ZipDownloadResponse
{
}

/// <summary>
/// Describes ZIP download responses as binary files. Minimal APIs can declare the
/// response content type but not its schema, so Swashbuckle would otherwise leave it empty.
/// </summary>
public sealed class BinaryFileOperationFilter : IOperationFilter
{
	public void Apply(OpenApiOperation operation, OperationFilterContext context)
	{
		var returnsZip = context.ApiDescription.ActionDescriptor.EndpointMetadata
			.OfType<ZipDownloadResponse>()
			.Any();

		if (!returnsZip || !operation.Responses.TryGetValue("200", out var response))
		{
			return;
		}

		response.Content["application/zip"] = new OpenApiMediaType
		{
			Schema = new OpenApiSchema
			{
				Type = "string",
				Format = "binary",
			},
		};
	}
}
