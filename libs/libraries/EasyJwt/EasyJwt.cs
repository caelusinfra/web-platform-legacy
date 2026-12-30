using System.Text.Json;
using JWT;
using JWT.Algorithms;
using JWT.Serializers;

namespace Aisaka.Libraries.EasyJwt;

public class EasyJwt
{
    // JWT Config
    private static readonly IJwtAlgorithm Algorithm = new HMACSHA512Algorithm();
    private static readonly IJsonSerializer Serializer = new JsonNetSerializer();
    private static readonly IBase64UrlEncoder UrlEncoder = new JwtBase64UrlEncoder();
    private static readonly IDateTimeProvider DateTimeProvider = new UtcDateTimeProvider();
    private static readonly IJwtValidator Validator = new JwtValidator(Serializer, DateTimeProvider);
    private static readonly IJwtEncoder Encoder = new JwtEncoder(Algorithm, Serializer, UrlEncoder);
    private static readonly IJwtDecoder Decoder = new JwtDecoder(Serializer, Validator, UrlEncoder, Algorithm);

    public string CreateJwt<T>(T obj, string secretKey)
    {
        var token = Encoder.Encode(obj, secretKey);
        if (token == null) throw new NullReferenceException();
        return token;
    }

    public T DecodeJwt<T>(string token, string secretKey)
    {
        var json = Decoder.Decode(token, secretKey, true);
        if (json == null) throw new NullReferenceException();
        var result = JsonSerializer.Deserialize<T>(json);
        if (result == null) throw new NullReferenceException();
        return result;
    }
}
