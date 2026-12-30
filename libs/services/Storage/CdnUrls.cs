namespace Aisaka.Services.Storage;
// hi

public static class CdnUrls
{
    public static string Asset(string hash) =>
        Configuration.CdnAssetBaseUrl + "/" + hash;

    public static string Thumbnail(string file) =>
        Configuration.CdnThumbnailBaseUrl + "/" + file;

    public static string GroupIcon(string file) =>
        Configuration.CdnThumbnailBaseUrl + "/" + file;
}
