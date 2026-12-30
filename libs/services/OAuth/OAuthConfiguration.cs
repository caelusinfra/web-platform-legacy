namespace Aisaka.Services.OAuth;

public class OAuthClient
{
    public string clientId { get; set; } = "";
    public string name { get; set; } = "";
    public List<string> redirectUris { get; set; } = new();
}

public static class OAuthConfiguration
{
    private static List<OAuthClient>? _clients;
    private static string? _accessTokenSigningKey;

    public static void Configure(List<OAuthClient> clients, string accessTokenSigningKey)
    {
        if (_clients != null) throw new Exception("Already configured");
        _clients = clients;
        _accessTokenSigningKey = accessTokenSigningKey;
    }

    public static string AccessTokenSigningKey =>
        _accessTokenSigningKey ?? throw new Exception("OAuthConfiguration not configured");

    public static OAuthClient? FindClient(string clientId)
    {
        var clients = _clients ?? throw new Exception("OAuthConfiguration not configured");
        return clients.FirstOrDefault(c => string.Equals(c.clientId, clientId, StringComparison.Ordinal));
    }

    public static bool IsValidRedirectUri(string clientId, string redirectUri)
    {
        var client = FindClient(clientId);
        return client != null && client.redirectUris.Contains(redirectUri, StringComparer.Ordinal);
    }
}
