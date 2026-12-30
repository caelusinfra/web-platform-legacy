using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Aisaka.WebCore.Exceptions;
using Aisaka.Services;
using Aisaka.Services.OAuth;
using Aisaka.Services.Exceptions;
using Aisaka.WebCore.Attributes;
using Aisaka.WebCore.Middleware;
using BadRequestException = Aisaka.WebCore.Exceptions.BadRequestException;

namespace Aisaka.Web.Controllers.Auth;

internal class TokenRequest
{
    public string? grant_type { get; set; }
    public string? code { get; set; }
    public string? code_verifier { get; set; }
    public string? client_id { get; set; }
    public string? redirect_uri { get; set; }
    public string? refresh_token { get; set; }
}

internal class RevokeRequest
{
    public string? refresh_token { get; set; }
}

[ApiController, Host("auth.caelus.lol"), Route("/v1/oauth")]
public class OAuthControllerV1 : ControllerBase
{
    [HttpGet("authorize")]
    public async Task<IActionResult> Authorize([FromQuery] string? response_type, [FromQuery] string? client_id, [FromQuery] string? redirect_uri, [FromQuery] string? code_challenge, [FromQuery] string? code_challenge_method, [FromQuery] string? state)
    {
        if (response_type != "code")
            throw new BadRequestException(0, "response_type must be 'code'.");
        if (code_challenge_method != "S256")
            throw new BadRequestException(0, "code_challenge_method must be 'S256'.");
        if (string.IsNullOrWhiteSpace(code_challenge))
            throw new BadRequestException(0, "code_challenge is required.");
        if (string.IsNullOrWhiteSpace(client_id) || string.IsNullOrWhiteSpace(redirect_uri))
            throw new BadRequestException(0, "client_id and redirect_uri are required.");
        if (!OAuthConfiguration.IsValidRedirectUri(client_id, redirect_uri))
            throw new BadRequestException(0, "Unknown client_id or redirect_uri.");

        if (userSession == null)
        {
            return Redirect($"https://{Aisaka.Configuration.ReallyBasedUrl}/auth/login");
        }

        if (!await StaffFilterAttribute.IsStaff(userSession.userId))
            throw new ForbiddenException(0, "Not permitted");

        var code = await OAuth.IssueAuthorizationCode(userSession.userId, userSession.username, userSession.displayName, client_id, code_challenge, redirect_uri);

        var target = QueryHelpers.AddQueryString(redirect_uri, "code", code);
        if (!string.IsNullOrEmpty(state))
            target = QueryHelpers.AddQueryString(target, "state", state);

        Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.AdminApi,
            "[info] OAuth code issued to user {0} for client {1}", userSession.userId, client_id);

        return Redirect(target);
    }

    [HttpPost("token"), EnableRateLimiting(RateLimitPolicies.Strict)]
    public async Task<dynamic> Token()
    {
        var requestBody = await GetRequestBody();
        if (string.IsNullOrEmpty(requestBody))
            throw new BadRequestException(0, "Empty request body.");

        TokenRequest request;
        try
        {
            request = JsonConvert.DeserializeObject<TokenRequest>(requestBody) ?? throw new Exception();
        }
        catch
        {
            throw new BadRequestException(0, "Malformed request body.");
        }

        return request.grant_type switch
        {
            "authorization_code" => await HandleAuthorizationCodeGrant(request),
            "refresh_token" => await HandleRefreshTokenGrant(request),
            _ => throw new BadRequestException(0, "Unsupported grant_type."),
        };
    }

    private async Task<dynamic> HandleAuthorizationCodeGrant(TokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.code) || string.IsNullOrWhiteSpace(request.code_verifier)
            || string.IsNullOrWhiteSpace(request.client_id) || string.IsNullOrWhiteSpace(request.redirect_uri))
            throw new BadRequestException(0, "code, code_verifier, client_id and redirect_uri are required.");

        var entry = await OAuth.ConsumeAuthorizationCode(request.code);
        if (entry == null)
            throw new RobloxException(400, 0, "Invalid, expired, or already-used authorization code.");

        if (entry.clientId != request.client_id || entry.redirectUri != request.redirect_uri)
            throw new RobloxException(400, 0, "Authorization code does not match this client/redirect_uri.");
        if (!OAuth.VerifyPkce(request.code_verifier, entry.codeChallenge))
            throw new RobloxException(400, 0, "PKCE verification failed.");

        var refreshToken = await OAuth.IssueInitialRefreshToken(entry.userId, entry.username, entry.displayName, entry.clientId);
        var tokens = OAuth.IssueAccessTokenPair(entry.userId, entry.username, entry.displayName, entry.clientId, refreshToken);

        Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.AdminApi,
            "[info] OAuth tokens issued to user {0} for client {1}", entry.userId, entry.clientId);

        return ToResponse(tokens);
    }

    private async Task<dynamic> HandleRefreshTokenGrant(TokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.refresh_token))
            throw new BadRequestException(0, "refresh_token is required.");

        var (result, userId, username, displayName, clientId, newRefreshToken) = await OAuth.RotateRefreshToken(request.refresh_token);
        switch (result)
        {
            case RefreshResult.Reused:
                throw new RobloxException(401, 0, "Refresh token has already been used.");
            case RefreshResult.Invalid:
                throw new RobloxException(401, 0, "Invalid or expired refresh token.");
        }

        var tokens = OAuth.IssueAccessTokenPair(userId, username, displayName, clientId, newRefreshToken!);
        return ToResponse(tokens);
    }

    [HttpPost("revoke")]
    public async Task<dynamic> Revoke()
    {
        var requestBody = await GetRequestBody();
        if (string.IsNullOrEmpty(requestBody))
            return new { revoked = true };

        RevokeRequest? request;
        try
        {
            request = JsonConvert.DeserializeObject<RevokeRequest>(requestBody);
        }
        catch
        {
            throw new BadRequestException(0, "Malformed request body.");
        }

        if (!string.IsNullOrWhiteSpace(request?.refresh_token))
            await OAuth.RevokeRefreshToken(request.refresh_token);

        return new { revoked = true };
    }

    private static dynamic ToResponse(IssuedTokens tokens) => new
    {
        access_token = tokens.AccessToken,
        refresh_token = tokens.RefreshToken,
        token_type = "Bearer",
        expires_in = tokens.ExpiresIn,
    };
}
