// ReSharper disable InconsistentNaming
#pragma warning disable CS8618
namespace Aisaka;

public static class DiscordConfiguration
{
    public static string DiscordClientID { get; set; }
    public static string DiscordRedirect { get; set; }
    public static string DiscordClientSecret { get; set; }
    public static string Token { get; set; }
    public static string GuildId { get; set; }
}

public static class Configuration
{
    public static string IpHashPepper { get; set; }
    public static string MacHashPepper { get; set; }
    public static string CdnAssetBaseUrl { get; set; }
    public static string CdnThumbnailBaseUrl { get; set; }

    public static string R2ServiceUrl { get; set; }
    public static string R2AccessKeyId { get; set; }
    public static string R2SecretAccessKey { get; set; }
    public static string R2AssetsBucket { get; set; }
    public static string R2ThumbnailsBucket { get; set; }
    public static string StorageDirectory { get; set; }
    public static string PublicDirectory { get; set; }
    public static string XmlTemplatesDirectory { get; set; }
    public static string JsonDataDirectory { get; set; }
    public static string AdminBundleDirectory { get; set; }
    public static string ReallyBasedUrl { get; set; }
    public static string BaseUrl { get; set; }
    public static string[] CSOrigin { get; set; } = Array.Empty<string>();
    public static string HCaptchaPublicKey { get; set; }
    public static string HCaptchaPrivateKey { get; set; }
    public static string RccAuthorization { get; set; }
    public static string RobloxOpenCloudApiKey { get; set; }
    public static string RobloxSessionCookie { get; set; }
    public static long PackageShirtAssetId { get; set; }
    public static long PackagePantsAssetId { get; set; }
    private static IEnumerable<long>? _SignupAssetIds { get; set; }

    public static IEnumerable<long> SignupAssetIds
    {
        get => _SignupAssetIds ?? ArraySegment<long>.Empty;
        set
        {
            if (_SignupAssetIds != null)
                throw new Exception("Cannot set startup asset ids - they are not null.");
            _SignupAssetIds = value;
        }
    }
    private static IEnumerable<long>? _SignupAvatarAssetIds { get; set; }

    public static IEnumerable<long> SignupAvatarAssetIds
    {
        get => _SignupAvatarAssetIds ?? ArraySegment<long>.Empty;
        set
        {
            if (_SignupAvatarAssetIds != null)
                throw new Exception("Cannot set signup avatar asset ids, they are not null");
            _SignupAvatarAssetIds = value;
        }
    }

    public static bool IsAuthorizedGameOrRccRequest(string? accessKeyHeader)
    {
        if (string.IsNullOrEmpty(accessKeyHeader))
            return false;
        return FixedTimeEquals(accessKeyHeader, RccAuthorization);
    }

    private static bool FixedTimeEquals(string provided, string? expected)
    {
        if (string.IsNullOrEmpty(expected))
            return false;
        var a = System.Text.Encoding.UTF8.GetBytes(provided);
        var b = System.Text.Encoding.UTF8.GetBytes(expected);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(a, b);
    }
}
