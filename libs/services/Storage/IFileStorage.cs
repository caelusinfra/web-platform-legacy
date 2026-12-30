namespace Aisaka.Services.Storage;

public enum StorageArea
{
    Asset,
    Thumbnail,
    GroupIcon,
}

public interface IFileStorage
{
    Task PutIfAbsentAsync(StorageArea area, string fileName, Stream content);

    Task PutAsync(StorageArea area, string fileName, Stream content);

    Task<Stream> GetAsync(StorageArea area, string fileName);

    Task DeleteAsync(StorageArea area, string fileName);

    Task<bool> ExistsAsync(StorageArea area, string fileName);
}
