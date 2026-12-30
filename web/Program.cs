using Aisaka.Rendering;
using Aisaka.WebCore.Middleware;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;
using Aisaka.Services;
using Aisaka.Services.OAuth;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Web.Hubs;
using Aisaka.WebCore.Exceptions;
using Aisaka.Libraries.Exceptions;
using Aisaka.Services.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Aisaka.DataAccess;
using Microsoft.EntityFrameworkCore;

using NetCord;
using NetCord.Rest;
using Aisaka.Web.Discord;

using Aisaka.ClientSettings;
using Aisaka.ConfigurationV2;
using Aisaka.Economy;

var domain = AppDomain.CurrentDomain;
domain.SetData("REGEX_DEFAULT_MATCH_TIMEOUT", TimeSpan.FromSeconds(5));

IConfiguration configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

var builder = WebApplication.CreateBuilder(args);

/* Add Database context */

// TODO (karma) 7/7/2026
// Use builder.Configuration.GetConnectionString instead of configuration.GetSection
builder.Services.AddDbContext<AisakaDbContext>(options =>
    options.UseNpgsql(configuration.GetSection("Postgres").Value));

/* Service registration */
builder.Services.AddScoped<IWebSettingsProvider, WebSettingsProvider>();

builder.Services.AddScoped<IFeatureFlagsRepository, FeatureFlagsRepository>();
builder.Services.AddScoped<IClientSettingsService, ClientSettingsService>();

builder.Services.AddScoped<IPromoCodesRepository, PromoCodesRepository>();
builder.Services.AddScoped<IPromoCodeRedemptionsRepository, PromoCodeRedemptionsRepository>();
builder.Services.AddScoped<IPromoCodeAwardsRepository, PromoCodeAwardsRepository>();
builder.Services.AddScoped<IPromoCodesService, PromoCodesService>();

builder.Services.AddSingleton<SecurityNotary>();

// TODO (karma) 7/2/2026
// Please, remove this junk.
Aisaka.Services.Database.Configure(configuration.GetSection("Postgres").Value);
Aisaka.Services.Cache.Configure(configuration.GetSection("Redis").Value);

Aisaka.Configuration.CdnAssetBaseUrl = configuration.GetSection("Cdn:AssetBaseUrl").Value;
Aisaka.Configuration.CdnThumbnailBaseUrl = configuration.GetSection("Cdn:ThumbnailBaseUrl").Value;

Aisaka.Configuration.R2ServiceUrl = configuration.GetSection("R2:ServiceUrl").Value;
Aisaka.Configuration.R2AccessKeyId = configuration.GetSection("R2:AccessKeyId").Value;
Aisaka.Configuration.R2SecretAccessKey = configuration.GetSection("R2:SecretAccessKey").Value;
Aisaka.Configuration.R2AssetsBucket = configuration.GetSection("R2:AssetsBucket").Value;
Aisaka.Configuration.R2ThumbnailsBucket = configuration.GetSection("R2:ThumbnailsBucket").Value;
if (string.IsNullOrEmpty(Aisaka.Configuration.R2ServiceUrl) ||
    string.IsNullOrEmpty(Aisaka.Configuration.R2AccessKeyId) ||
    string.IsNullOrEmpty(Aisaka.Configuration.R2SecretAccessKey) ||
    string.IsNullOrEmpty(Aisaka.Configuration.R2AssetsBucket) ||
    string.IsNullOrEmpty(Aisaka.Configuration.R2ThumbnailsBucket))
    throw new Exception("R2:ServiceUrl/AccessKeyId/SecretAccessKey/AssetsBucket/ThumbnailsBucket must all be set in appsettings.json.");
if (string.IsNullOrEmpty(Aisaka.Configuration.CdnAssetBaseUrl) ||
    string.IsNullOrEmpty(Aisaka.Configuration.CdnThumbnailBaseUrl))
    throw new Exception("Cdn:AssetBaseUrl and Cdn:ThumbnailBaseUrl must be set in appsettings.json.");
Aisaka.Services.Storage.FileStorage.ConfigureR2(
    Aisaka.Configuration.R2ServiceUrl,
    Aisaka.Configuration.R2AccessKeyId,
    Aisaka.Configuration.R2SecretAccessKey,
    Aisaka.Configuration.R2AssetsBucket,
    Aisaka.Configuration.R2ThumbnailsBucket);
Aisaka.Configuration.StorageDirectory = configuration.GetSection("Directories:Storage").Value;
Aisaka.Configuration.PublicDirectory = configuration.GetSection("Directories:Public").Value;
Aisaka.Configuration.XmlTemplatesDirectory = configuration.GetSection("Directories:XmlTemplates").Value;
Aisaka.Configuration.JsonDataDirectory = configuration.GetSection("Directories:JsonData").Value;
Aisaka.Configuration.AdminBundleDirectory = configuration.GetSection("Directories:AdminBundle").Value;
Aisaka.Configuration.BaseUrl = configuration.GetSection("BaseUrl").Value;
Aisaka.Configuration.ReallyBasedUrl = configuration.GetSection("ReallyBasedUrl").Value ?? throw new Exception("ReallyBasedUrl must be set in appsettings.json");
Aisaka.Configuration.CSOrigin = configuration.GetSection("CSOrigin").GetChildren().Select(c => c.Value!).ToArray();
Aisaka.Configuration.IpHashPepper = configuration.GetSection("IpHashPepper").Value ?? throw new Exception("IpHashPepper must be set in appsettings.json");
Aisaka.Configuration.MacHashPepper = configuration.GetSection("MacHashPepper").Value ?? throw new Exception("MacHashPepper must be set in appsettings.json");
Aisaka.Configuration.HCaptchaPublicKey = configuration.GetSection("HCaptcha:Public").Value;
Aisaka.Configuration.HCaptchaPrivateKey = configuration.GetSection("HCaptcha:Private").Value;
Aisaka.Configuration.RccAuthorization = configuration.GetSection("RccAuthorization").Value;
Aisaka.Configuration.RobloxOpenCloudApiKey = configuration.GetSection("Roblox:OpenCloudApiKey").Value;
Aisaka.Configuration.RobloxSessionCookie = configuration.GetSection("Roblox:SessionCookie").Value;

Aisaka.Services.GameInstancesService.Configure(configuration.GetSection("Jwt:GameAuthSessions").Value ?? throw new Exception("Jwt:GameAuthSessions must be set in appsettings.json"));

Aisaka.Configuration.PackageShirtAssetId = long.Parse(configuration.GetSection("PackageShirtAssetId").Value);
Aisaka.Configuration.PackagePantsAssetId = long.Parse(configuration.GetSection("PackagePantsAssetId").Value);

var assetIdsStart = configuration.GetSection("SignupAssetIds").GetChildren().Select(assetIdStr => long.Parse(assetIdStr.Value));
Aisaka.Configuration.SignupAssetIds = assetIdsStart;
Aisaka.Configuration.SignupAvatarAssetIds =
    configuration.GetSection("SignupAvatarAssetIds").GetChildren().Select(c => long.Parse(c.Value));

FeatureFlags.StartUpdateFlagTask();
Aisaka.Web.Security.AbuseDetection.StartRetentionTask();
Aisaka.WebCore.Attributes.StaffFilterAttribute.Configure(long.Parse(configuration.GetSection("OwnerUserId").Value));

var oauthClients = configuration.GetSection("OAuth:Clients").Get<List<OAuthClient>>()
    ?? throw new Exception("OAuth:Clients must be set in appsettings.json");
OAuthConfiguration.Configure(
    oauthClients,
    configuration.GetSection("Jwt:OAuthAccessTokens").Value ?? throw new Exception("Jwt:OAuthAccessTokens must be set in appsettings.json"));

Aisaka.Web.BackgroundServices.FixThumbnails.StartThumbnailFixLoop();

// Discord oauth config
Aisaka.DiscordConfiguration.DiscordClientID = configuration.GetSection("Discord:ClientId").Value;
Aisaka.DiscordConfiguration.DiscordRedirect = configuration.GetSection("Discord:Redirect").Value;
Aisaka.DiscordConfiguration.DiscordClientSecret = configuration.GetSection("Discord:ClientSecret").Value;
Aisaka.DiscordConfiguration.Token = configuration.GetSection("Discord:Token").Value;
Aisaka.DiscordConfiguration.GuildId = configuration.GetSection("Discord:GuildId").Value ?? string.Empty;

// Add services to the container.
builder.Services.AddHostedService<Aisaka.Web.Discord.Bot>();
builder.Services.AddHostedService<Aisaka.Web.BackgroundServices.GameServerCleanupService>();
builder.Services.AddRazorPages();
builder.Services.AddControllers(mvc =>
{
    
})
.AddApplicationPart(typeof(Aisaka.ClientSettings.ClientSettingsService).Assembly)
.AddJsonOptions(o =>
{
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.JsonSerializerOptions.PropertyNamingPolicy = null;
});
builder.Services.AddSignalR();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});
builder.Services.AddRateLimiting();

var app = builder.Build();

app.UseResponseCompression();
app.UseRobloxRequestDecompression();
app.UseApiRouting();
app.UseRouting();

/*
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AisakaDbContext>();
    db.Database.Migrate();
}
*/

var prepareResponseForCache = (StaticFileResponseContext ctx) =>
{
    const int durationInSeconds = 86400 * 365;
    ctx.Context.Response.Headers[HeaderNames.CacheControl] = "public,max-age=" + durationInSeconds;
    ctx.Context.Response.Headers.Remove(HeaderNames.LastModified);
};

// Should be public
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Aisaka.Configuration.PublicDirectory + "UnsecuredContent/"),
    RequestPath = "/UnsecuredContent",
    OnPrepareResponse = prepareResponseForCache,
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Aisaka.Configuration.PublicDirectory + "img/"),
    RequestPath = "/img",
    OnPrepareResponse = prepareResponseForCache,
});


app.UseRobloxSessionMiddleware();
app.UseRobloxPlayerCorsMiddleware(); // cors varies depending on authentication status, so it must be after session middleware

app.UseRobloxCsrfMiddleware();
app.UseRootRoutesMiddleware();

Aisaka.WebCore.Middleware.CsrfMiddleware.Configure(configuration.GetSection("Jwt:Csrf").Value ?? throw new Exception("Jwt:Csrf must be set in appsettings.json"));

app.UseMiddleware<FrontendProxyMiddleware>();
app.UseRateLimiter();
//help
app.UseExceptionHandler(exApp => exApp.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    int statusCode;
    object body;

    if (ex is HttpBaseException httpEx)
    {
        statusCode = (int)httpEx.statusCode;
        body = new { errors = httpEx.errors.Select(e => new { message = e.errorMessage, code = e.errorCode }) };
    }
    else if (ex is RobloxException rEx)
    {
        statusCode = rEx.statusCode;
        body = new { errors = new[] { new { message = rEx.errorMessage, code = rEx.errorCode } } };
    }
    else if (ex is LogicException logEx)
    {
        statusCode = logEx.failType switch
        {
            FailType.BadRequest => 400,
            FailType.FloodCheck => 429,
            _ => 500,
        };
        body = new { errors = new[] { new { message = logEx.errorMessage, code = logEx.errorCode } } };
    }
    else if (ex is RecordNotFoundException)
    {
        statusCode = 400;
        body = new { errors = new[] { new { message = "NotFound", code = 0 } } };
    }
    else if (ex is Aisaka.Services.CooldownException)
    {
        statusCode = 429;
        body = new { errors = new[] { new { message = "Too many requests. Try again in a few minutes.", code = 0 } } };
    }
    else
    {
        Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.HttpRequest, "[error] Unknown exception caught by ErrorController.\n{0}\n{1}", ex?.Message, ex?.StackTrace);
        statusCode = 500;
        body = new { errors = new[] { new { message = "InternalServerError", code = 0} } };
    }

    var embed = new EmbedProperties()
            .WithColor(new Color(0xED4245))
            .WithTitle($"Stack Trace: {ex?.Message}")
            .WithDescription(ex?.StackTrace ?? "fuck yoo, go check logs");

    //await Logs.SendAsync(1524544194453045459, embed);

    ctx.Response.StatusCode = statusCode;
    ctx.Response.ContentType = "application/json";
    await ctx.Response.WriteAsJsonAsync(body);
}));

app.MapRazorPages();
app.MapControllers();
app.MapHub<ChatHub>("/chat");

RenderingHandler.Configure(configuration.GetSection("Render:BaseUrl").Value ?? "");
SessionMiddleware.Configure(configuration.GetSection("Jwt:Sessions").Value ?? throw new Exception("Jwt:Sessions must be set in appsettings.json"));

Task.Run(async () =>
{
    await Task.Delay(TimeSpan.FromSeconds(5));
    using var assets = Aisaka.Services.ServiceProvider.GetOrCreate<AssetsService>();
    await assets.FixAssetImagesWithoutMetadata();
});

ThreadPool.SetMinThreads(400, 400);
app.Run();
