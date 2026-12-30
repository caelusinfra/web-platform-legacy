namespace Aisaka.Services.Storage;

public static class FileStorage
{
    private static R2FileStorage? _r2;

    public static void ConfigureR2(string serviceUrl, string accessKeyId, string secretAccessKey,
        string assetsBucket, string thumbnailsBucket)
    {
        _r2 = new R2FileStorage(serviceUrl, accessKeyId, secretAccessKey, assetsBucket, thumbnailsBucket);
    }

    private static IFileStorage Current =>
        _r2 ?? throw new Exception("FileStorage is not configured, set the R2 section in appsettings.json.");

    public static Task PutIfAbsentAsync(StorageArea area, string fileName, Stream content) =>
        Current.PutIfAbsentAsync(area, fileName, content);

    public static Task PutAsync(StorageArea area, string fileName, Stream content) =>
        Current.PutAsync(area, fileName, content);

    public static Task<Stream> GetAsync(StorageArea area, string fileName) =>
        Current.GetAsync(area, fileName);

    public static Task DeleteAsync(StorageArea area, string fileName) =>
        Current.DeleteAsync(area, fileName);

    public static Task<bool> ExistsAsync(StorageArea area, string fileName) =>
        Current.ExistsAsync(area, fileName);
}
