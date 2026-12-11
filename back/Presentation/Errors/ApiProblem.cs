namespace Tilemgr.Presentation.Errors;

/// <summary>
/// Builds RFC 9457 problem responses that always carry an <see cref="ApiErrorCodes"/>
/// value in the <c>code</c> extension.
/// </summary>
public static class ApiProblem
{
	public static IResult Create(int statusCode, string code, string title, string detail) =>
		Results.Problem(
			statusCode: statusCode,
			title: title,
			detail: detail,
			extensions: new Dictionary<string, object?> { ["code"] = code });

	public static IResult Validation(IDictionary<string, string[]> errors) =>
		Results.ValidationProblem(
			errors,
			extensions: new Dictionary<string, object?> { ["code"] = ApiErrorCodes.ValidationError });
}
