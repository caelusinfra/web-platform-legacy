using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using Aisaka.Libraries.EasyJwt;

namespace Aisaka.Services.OAuth;

// Not ideal

public class AuthorizationCodeEntry
{
    public long userId { get; set; }
    public string username { get; set; }
    public string displayName { get; set; }
    public string clientId { get; set; } = "";
    public string codeChallenge { get; set; } = "";
    public string redirectUri { get; set; } = "";
}

internal class RefreshFamilyEntry
{
    public long userId { get; set; }
    public string username { get; set; } = "";
    public string displayName { get; set; } = "";
    public string clientId { get; set; } = "";
    public string currentTokenHash { get; set; } = "";
}

public class AccessTokenPayload
{
    public long userId { get; set; }
    public string username { get; set; }
    public string displayName { get; set; }
    public string clientId { get; set; } = "";
    public long iat { get; set; }
    public long exp { get; set; }
    public string jti { get; set; } = "";
    public string typ { get; set; } = "oauth_access";
}

public record IssuedTokens(string AccessToken, string RefreshToken, long ExpiresIn);

public enum RefreshResult
{
    Invalid,
    Reused,
    Ok,
}

public static class OAuth
{
    private const string CodePrefix = "oauth:code:v1:";
    private const string FamilyPrefix = "oauth:refresh-family:v1:";
    private static readonly TimeSpan CodeTtl = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan AccessTokenTtl = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshFamilyTtl = TimeSpan.FromDays(30);

    private static IDatabase Db => Aisaka.Cache.DistributedCache.redis.GetDatabase(0);
    private static readonly EasyJwt Jwt = new();

    public static string ComputeS256Challenge(string verifier)
    {
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        return Base64UrlEncode(hash);
    }

    public static bool VerifyPkce(string verifier, string expectedChallenge) =>
        FixedTimeEquals(ComputeS256Challenge(verifier), expectedChallenge);

    public static async Task<string> IssueAuthorizationCode(long userId, string username, string displayName, string clientId, string codeChallenge, string redirectUri)
    {
        var code = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var entry = new AuthorizationCodeEntry
        {
            userId = userId,
            username = username,
            displayName = displayName,
            clientId = clientId,
            codeChallenge = codeChallenge,
            redirectUri = redirectUri,
        };
        await Db.StringSetAsync(CodePrefix + code, JsonSerializer.Serialize(entry), CodeTtl);
        return code;
    }

    public static async Task<AuthorizationCodeEntry?> ConsumeAuthorizationCode(string code)
    {
        var raw = await Db.StringGetDeleteAsync(CodePrefix + code);
        if (!raw.HasValue) return null;
        try
        {
            return JsonSerializer.Deserialize<AuthorizationCodeEntry>((string)raw!);
        }
        catch
        {
            return null;
        }
    }

    public static IssuedTokens IssueAccessTokenPair(long userId, string username, string displayName, string clientId, string refreshToken)
    {
        var now = DateTimeOffset.UtcNow;
        var payload = new AccessTokenPayload
        {
            userId = userId,
            username = username,
            displayName = displayName,
            clientId = clientId,
            iat = now.ToUnixTimeSeconds(),
            exp = now.Add(AccessTokenTtl).ToUnixTimeSeconds(),
            jti = Guid.NewGuid().ToString(),
        };
        var accessToken = Jwt.CreateJwt(payload, OAuthConfiguration.AccessTokenSigningKey);
        Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth,
            "[info] issued access token with key fingerprint {0}", KeyFingerprint(OAuthConfiguration.AccessTokenSigningKey));
        return new IssuedTokens(accessToken, refreshToken, (long)AccessTokenTtl.TotalSeconds);
    }

    // Short, non-reversible fingerprint of the signing key — safe to log (unlike the key
    // itself) and lets us directly compare "key used to sign" vs "key used to validate"
    // without ever printing the actual secret.
    private static string KeyFingerprint(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..8];

    public static AccessTokenPayload? ValidateAccessToken(string token)
    {
        AccessTokenPayload payload;
        try
        {
            payload = Jwt.DecodeJwt<AccessTokenPayload>(token, OAuthConfiguration.AccessTokenSigningKey);
        }
        catch (Exception ex)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth,
                "[warn] ValidateAccessToken decode failed with key fingerprint {0}: {1}: {2}",
                KeyFingerprint(OAuthConfiguration.AccessTokenSigningKey), ex.GetType().Name, ex.Message);
            return null;
        }

        if (payload.typ != "oauth_access")
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth,
                "[warn] ValidateAccessToken: typ was '{0}', expected 'oauth_access'", payload.typ);
            return null;
        }
        var nowSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (payload.exp < nowSeconds)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth,
                "[warn] ValidateAccessToken: expired, exp={0} now={1} (diff={2}s)",
                payload.exp, nowSeconds, nowSeconds - payload.exp);
            return null;
        }
        if (OAuthConfiguration.FindClient(payload.clientId) == null)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth,
                "[warn] ValidateAccessToken: clientId '{0}' not found in registry", payload.clientId);
            return null;
        }
        return payload;
    }

    private static string HashToken(string token) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string GenerateFamilyToken(string familyId) =>
        $"{familyId}.{Base64UrlEncode(RandomNumberGenerator.GetBytes(32))}";

    public static async Task<string> IssueInitialRefreshToken(long userId, string username, string displayName, string clientId)
    {
        var familyId = Guid.NewGuid().ToString("N");
        var token = GenerateFamilyToken(familyId);
        var entry = new RefreshFamilyEntry
        {
            userId = userId,
            username = username,
            displayName = displayName,
            clientId = clientId,
            currentTokenHash = HashToken(token),
        };
        await Db.StringSetAsync(FamilyPrefix + familyId, JsonSerializer.Serialize(entry), RefreshFamilyTtl);
        return token;
    }

    private const string RotateScript = @"
        local raw = redis.call('GET', KEYS[1])
        if not raw then
            return false
        end
        local data = cjson.decode(raw)
        if data.currentTokenHash ~= ARGV[1] then
            redis.call('DEL', KEYS[1])
            return 'REUSED'
        end
        data.currentTokenHash = ARGV[2]
        redis.call('SET', KEYS[1], cjson.encode(data), 'EX', ARGV[3])
        return raw
    ";

    public static async Task<(RefreshResult result, long userId, string username, string displayName, string clientId, string? newToken)> RotateRefreshToken(string presentedToken)
    {
        var dotIndex = presentedToken.IndexOf('.');
        if (dotIndex <= 0) return (RefreshResult.Invalid, 0, "", "", "", null);
        var familyId = presentedToken[..dotIndex];

        var presentedHash = HashToken(presentedToken);
        var newToken = GenerateFamilyToken(familyId);
        var newHash = HashToken(newToken);

        RedisResult result;
        try
        {
            result = await Db.ScriptEvaluateAsync(RotateScript,
                new RedisKey[] { FamilyPrefix + familyId },
                new RedisValue[] { presentedHash, newHash, (long)RefreshFamilyTtl.TotalSeconds });
        }
        catch
        {
            return (RefreshResult.Invalid, 0, "", "", "", null);
        }

        if (result.IsNull) return (RefreshResult.Invalid, 0, "", "", "", null);

        var resultString = (string?)result;
        if (resultString == "REUSED")
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.OAuth, "[warn] OAuth refresh token reuse detected, family {0} revoked", familyId);
            return (RefreshResult.Reused, 0, "", "", "", null);
        }

        var previous = JsonSerializer.Deserialize<RefreshFamilyEntry>(resultString!)!;
        return (RefreshResult.Ok, previous.userId, previous.username, previous.displayName, previous.clientId, newToken);
    }

    public static async Task RevokeRefreshToken(string presentedToken)
    {
        var dotIndex = presentedToken.IndexOf('.');
        if (dotIndex <= 0) return;
        var familyId = presentedToken[..dotIndex];
        await Db.KeyDeleteAsync(FamilyPrefix + familyId);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool FixedTimeEquals(string a, string b)
    {
        var aBytes = Encoding.UTF8.GetBytes(a);
        var bBytes = Encoding.UTF8.GetBytes(b);
        return aBytes.Length == bBytes.Length && CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
