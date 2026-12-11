using Tilemgr.Application;

namespace Tilemgr.Infra;

/// <summary>
/// Stores files on the local filesystem. The location returned by <see cref="Save"/>
/// is a public path so it can be persisted and later served by the Presentation layer.
/// </summary>
public sealed class LocalImageStorage : IImageStorage
{
	private readonly string _rootPath;
	private readonly string _publicPath;

	public LocalImageStorage(string rootPath, string publicPath)
	{
		_rootPath = rootPath;
		_publicPath = publicPath.TrimEnd('/');
	}

	public async Task<StoredFile?> Save(Stream content)
	{
		Directory.CreateDirectory(_rootPath);

		var storedFileName = $"{Guid.NewGuid():N}.png";
		var fullPath = Path.Combine(_rootPath, storedFileName);

		await using (var output = File.Create(fullPath))
		{
			await content.CopyToAsync(output);
		}

		await using var input = File.OpenRead(fullPath);

		if (!PngDimensions.TryRead(input, out var width, out var height))
		{
			File.Delete(fullPath);
			return null;
		}

		return new StoredFile($"{_publicPath}/{storedFileName}", width, height);
	}

	public Task<Stream?> OpenRead(string location)
	{
		var fullPath = ResolvePath(location);

		return Task.FromResult<Stream?>(
			File.Exists(fullPath) ? File.OpenRead(fullPath) : null);
	}

	public Task Delete(string location)
	{
		var fullPath = ResolvePath(location);

		if (File.Exists(fullPath))
		{
			File.Delete(fullPath);
		}

		return Task.CompletedTask;
	}

	private string ResolvePath(string location) =>
		Path.Combine(_rootPath, Path.GetFileName(location));
}
