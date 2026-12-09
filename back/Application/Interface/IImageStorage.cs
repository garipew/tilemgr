namespace Tilemgr.Application;

public sealed record StoredFile(string Location, int Width, int Height);

public interface IImageStorage
{
	Task<StoredFile?> Save(Stream content);
	Task<Stream?> OpenRead(string location);
	Task Delete(string location);
}
