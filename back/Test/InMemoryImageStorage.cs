using Tilemgr.Application;

namespace Tilemgr.Test;

public sealed class InMemoryImageStorage : IImageStorage
{
	private readonly Dictionary<string, byte[]> _files = new();
	private readonly int _width;
	private readonly int _height;
	private readonly bool _acceptsImage;
	private int _nextId = 1;

	public InMemoryImageStorage(int width = 64, int height = 64, bool acceptsImage = true)
	{
		_width = width;
		_height = height;
		_acceptsImage = acceptsImage;
	}

	public int SaveCount { get; private set; }
	public int DeleteCount { get; private set; }
	public int OpenReadCount { get; private set; }
	public string? LastSavedPath { get; private set; }
	public string? LastDeletedPath { get; private set; }
	public string? LastOpenedPath { get; private set; }

	public IReadOnlyDictionary<string, byte[]> Files => _files;

	public async Task<StoredFile?> Save(Stream content)
	{
		SaveCount++;

		using var buffer = new MemoryStream();
		await content.CopyToAsync(buffer);

		if (!_acceptsImage)
		{
			return null;
		}

		var path = $"/uploads/tilesets/{_nextId++}.png";

		_files[path] = buffer.ToArray();
		LastSavedPath = path;

		return new StoredFile(path, _width, _height);
	}

	public Task<Stream?> OpenRead(string location)
	{
		OpenReadCount++;
		LastOpenedPath = location;

		return Task.FromResult<Stream?>(_files.TryGetValue(location, out var content)
			? new MemoryStream(content)
			: null);
	}

	public Task Delete(string location)
	{
		if (_files.Remove(location))
		{
			DeleteCount++;
		}

		LastDeletedPath = location;
		return Task.CompletedTask;
	}
}
