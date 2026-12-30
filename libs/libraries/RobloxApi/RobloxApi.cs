using Aisaka.Logging;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Aisaka.Libraries.RobloxApi;

public class ProductDataResponse
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public Models.Assets.Type? AssetTypeId { get; set; }
    public bool? IsLimited { get; set; }
    public bool? IsLimitedUnique { get; set; }
    public DateTime? Created { get; set; }
    public DateTime? Updated { get; set; }
}

public class AssetDeliveryResponse
{
    public string? location { get; set; }
}

public class AssetDelivery
{
    public string location { get; set; }
    public string requestId { get; set; }
    public dynamic message {get; set; }
    public Models.Assets.Type assetTypeId { get; set; }
}

public class AssetDeliveryEntry
{
    public string? assetFormat { get; set; }
    public string? location { get; set; }
}

public class AssetDeliveryV2Response
{
    public Models.Assets.Type assetTypeId { get; set; }
    public IEnumerable<AssetDeliveryEntry>? locations { get; set; }
}

public class AssetDeliveryV1BatchResponse
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? location { get; set; }
    public string requestId { get; set; }
    public bool IsHashDynamic { get; set; }
    public bool IsCopyrightProtected { get; set; }
    public bool isArchived { get; set; }
    public int assetTypeId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<AssetDeliveryV1Error>? errors { get; set; }
}

public class AssetDeliveryV1Error
{
    public int code { get; set; }
    public string message { get; set; }
}

public class ProductInfoWithAssetDelivery : ProductDataResponse
{
    public string? location { get; set; }
}

public class UsersResponseV1
{
    public string? description { get; set; }
    public string? created { get; set; }
}

public class AssetTypeEntry
{
    public int id { get; set; }
    public string name { get; set; }
}

public class AvatarAsset
{
    public long id { get; set; }
    public AssetTypeEntry assetType { get; set; }
}

public class AvatarResponse
{
    public IEnumerable<AvatarAsset> assets { get; set; }
}

public class MultiGetDetailsRequestEntry
{
    public string itemType { get; set; }
    public long id { get; set; }
}

public class MultiGetDetailsRequest
{
    public IEnumerable<MultiGetDetailsRequestEntry> items { get; set; }
}

public class MultiGetDetailsResponseEntry
{
    public long id { get; set; }
    public string itemType { get; set; }
    public int price { get; set; }
    public string creatorType { get; set; }
    public long creatorTargetId { get; set; }
}

public class MultiGetDetailsResponse
{
    public IEnumerable<MultiGetDetailsResponseEntry> data { get; set; }
}

public class BundleItemEntry
{
    public long id { get; set; }
    public string name { get; set; }
    public string type { get; set; }
}

public class BundleProduct
{
    public long? priceInRobux { get; set; }
}

public class BundleResponseEntry
{
    public long id { get; set; }
    public string name { get; set; }
    public string description { get; set; }
    public string bundleType { get; set; }
    public List<BundleItemEntry> items { get; set; }
    public BundleProduct product { get; set; }
}

public class MultiGetBundlesResponse
{
    public List<BundleResponseEntry> data { get; set; }
}

public class BatchAssetRequest
{
    public long assetId { get; set; }
    public string assetType { get; set; }
    public string requestId { get; set; }
}

public class RobloxApi
{
    private static HttpClient _client { get; } = new(new HttpClientHandler()
    {
        AutomaticDecompression = DecompressionMethods.All,
    });
    private class RobloxApiHttpClient : HttpClient
    {
        public RobloxApiHttpClient() : base(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All })
        {
            DefaultRequestHeaders.Add("Cookie", $".ROBLOSECURITY={Aisaka.Configuration.RobloxSessionCookie}");
            DefaultRequestHeaders.Add("Accept", "*/*");
            DefaultRequestHeaders.Add("User-Agent", "Roblox/WinInet");
            DefaultRequestHeaders.Add("Roblox-Browser-Asset-Request", "false");
        }
    }

    private static HttpClient robloxApiClient { get; } = new RobloxApiHttpClient();

    private static readonly Regex ItemNameRegex = new("data-item-name=\"([^\"]+)\"", RegexOptions.Compiled);
    private static readonly Regex AssetTypeIdRegex = new("data-asset-type-id=\"([^\"]+)\"", RegexOptions.Compiled);
    public async Task<ProductInfoWithAssetDelivery> GetProductInfoAssetDelivery(long assetId)
    {
        // Literally all it gets is the "assetTypeId". Everything else is blank.
        using var cancel = new CancellationTokenSource();
        cancel.CancelAfter(TimeSpan.FromSeconds(30));
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://assetdelivery.roblox.com/v2/asset?id=" + assetId);
        request.Headers.Add("Cookie", $".ROBLOSECURITY={Aisaka.Configuration.RobloxSessionCookie}");

        var response = await _client.SendAsync(request, cancel.Token);
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("Unexpected status code from AssetDeliveryV2: " + response.StatusCode);
        }

        var str = await response.Content.ReadAsStringAsync(cancel.Token);
        var json = JsonSerializer.Deserialize<AssetDeliveryV2Response>(str);
        if (json == null)
            throw new Exception("Bad json from assetdelivery");
        return new ProductInfoWithAssetDelivery()
        {
            AssetTypeId = json.assetTypeId,
            Name = "Asset" + assetId,
            Description = "ConversionV1.0",
            Created = DateTime.UtcNow,
            Updated = DateTime.UtcNow,

            location = json.locations?.FirstOrDefault(a => a.assetFormat == "source")?.location,
        };
    }

    public static async Task<IEnumerable<AssetDeliveryV1BatchResponse>> GetAssetsFromBatch(List<BatchAssetRequest> assets, long? placeId = 1818)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://assetdelivery.roblox.com/v1/assets/batch");

        request.Content = new StringContent(JsonSerializer.Serialize(assets), Encoding.UTF8, "application/json");
        request.Headers.Add("Roblox-Place-Id", placeId.ToString());

        try
        {
            var result = await robloxApiClient.SendAsync(request);
            if (!result.IsSuccessStatusCode)
                return [];

            var response = await result.Content.ReadFromJsonAsync<IEnumerable<AssetDeliveryV1BatchResponse>>();
            return response ?? [];
        }
        catch (OperationCanceledException)
        {
            return [];
        }
    }

    public async Task<Stream> FetchAssetStreamAsync(string url)
    {
        try
        {
            return await _client.GetStreamAsync(url);
        }
        catch (HttpRequestException e)
        {
            throw new Exception("failed to fetch something: " + e.Message);
        }
    }

    public async Task<AssetDelivery?> GetAssetById(long assetId, long? placeId = 1818)
    {
        using var cancel = new CancellationTokenSource();
        cancel.CancelAfter(TimeSpan.FromSeconds(30));

        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://assetdelivery.roblox.com/v1/assetid/{assetId}");

        request.Headers.Add("Roblox-Place-Id", placeId.ToString());

        try
        {
            var result = await robloxApiClient.SendAsync(request, cancel.Token);

            var body = await result.Content.ReadAsStringAsync();
            var a = JsonSerializer.Deserialize<AssetDelivery>(body);
            a.message = body;
            return a;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<ProductDataResponse> GetProductInfoFromHtml(long assetId)
    {
        // why? well one reason: rate limits.
        // roblox heavily rate limits productinfo for some reason, but html doesn't seem as bad
        var watch = new Stopwatch();
        watch.Start();
        const int maxAttemptsMs = 60000;
        while (watch.ElapsedMilliseconds < maxAttemptsMs)
        {
            using var cancel = new CancellationTokenSource();
            cancel.CancelAfter(TimeSpan.FromMilliseconds(maxAttemptsMs));
            var url = $"https://www.roblox.com/catalog/{assetId}/-";
            var response = await _client.GetAsync(url, cancel.Token);
            if (!response.IsSuccessStatusCode)
            {
                Writer.Info(LogGroup.RealRobloxApi, "GetProductInfoHtml failed - " + response.StatusCode);
                await Task.Delay(TimeSpan.FromSeconds(2));
                continue;
            }

            var str = await response.Content.ReadAsStringAsync(cancel.Token);
            // regex
            var itemName = System.Web.HttpUtility.HtmlDecode(ItemNameRegex.Match(str).Groups[1].Value);
            var assetTypeId = Enum.Parse<Models.Assets.Type>(AssetTypeIdRegex.Match(str).Groups[1].Value);
            if (!Enum.IsDefined(assetTypeId))
            {
                throw new Exception("Invalid assetTypeId: " + assetTypeId);
            }
            // no way to get some values like created :(
            // we can technically get the description with regex but that might break easily
            return new ProductDataResponse()
            {
                Created = DateTime.UtcNow,
                AssetTypeId = assetTypeId,
                Description = "",
                Name = itemName,
                Updated = DateTime.UtcNow,
            };

        }

        throw new Exception("Timeout getting details from html");
    }
    
    public async Task<ProductDataResponse> GetProductInfo(long assetId, bool allFieldsRequired = false)
    {
        var watch = new Stopwatch();
        watch.Start();
        const int maxAttemptTimeMs = 5000;
        
        while (watch.ElapsedMilliseconds < maxAttemptTimeMs)
        {
            try
            {
                using var cancel = new CancellationTokenSource();
                cancel.CancelAfter(TimeSpan.FromMilliseconds(maxAttemptTimeMs));
                var url = $"https://economy.roblox.com/v2/assets/{assetId}/details";

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Cookie", $".ROBLOSECURITY={Aisaka.Configuration.RobloxSessionCookie}");

                var result = await _client.SendAsync(request, cancel.Token);
                if (result.StatusCode is HttpStatusCode.TooManyRequests)
                {
                    Writer.Info(LogGroup.RealRobloxApi, "conversion error - got 429 during getproductinfo");
                    if (allFieldsRequired)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1), cancel.Token);
                        continue;
                    }
                    break; // switch to html
                }
                if (!result.IsSuccessStatusCode)
                    throw new Exception("Unexpected response from Roblox: " + result.StatusCode + " (URL=" + url + ")");
                var str = await result.Content.ReadAsStringAsync(cancel.Token);
                var des = JsonSerializer.Deserialize<ProductDataResponse>(str);
                if (des == null)
                    throw new Exception("Null product data response from Roblox");
                return des;
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
        // last attempt
        return await GetProductInfoFromHtml(assetId);
    }

    public async Task<Stream> GetStreamAsync(string url)
    {
        var strResult = await _client.GetAsync(url);
        if (!strResult.IsSuccessStatusCode)
            throw new Exception("Bad response in GetStreamAsync: " + strResult.StatusCode);
        return await strResult.Content.ReadAsStreamAsync();
    }

    public async Task<Stream> GetAssetContent(long assetId, long? version = 0)
    {
        const int maxRetries = 5;
        for (var attempt = 0; ; attempt++)
        {
            string url = $"https://assetdelivery.roblox.com/v1/assetId/{assetId}/version/{version}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            var result = await _client.SendAsync(request);
            if (result.StatusCode is HttpStatusCode.TooManyRequests)
            {
                if (attempt >= maxRetries)
                    Writer.Info(LogGroup.RealRobloxApi, "GetAssetContent was rate limited after " + maxRetries + " retries (asset " + assetId + ")");
                await Task.Delay(TimeSpan.FromSeconds(2));
                continue;
            }
            if (!result.IsSuccessStatusCode)
                throw new Exception("Unexpected response from Roblox: " + result.StatusCode);
            var str = await result.Content.ReadAsStringAsync();
            var bod = JsonSerializer.Deserialize<AssetDeliveryResponse>(str);
            if (bod == null)
                throw new Exception("Null " + nameof(AssetDeliveryResponse) + " from Roblox");
            if (string.IsNullOrEmpty(bod.location))
                throw new Exception("Roblox did not give a URL for this asset content. Is the URL valid?");

            var strResult = await _client.GetAsync(bod.location);
            if (!strResult.IsSuccessStatusCode)
                throw new Exception("Failed to download asset content: " + strResult.StatusCode);

            var bytes = await strResult.Content.ReadAsByteArrayAsync();
            var search = Encoding.ASCII.GetBytes("roblox.com");
            var replace = Encoding.ASCII.GetBytes(Aisaka.Configuration.ReallyBasedUrl);

            for (int i = 0; i <= bytes.Length - search.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < search.Length; j++)
                {
                    if (bytes[i + j] != search[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match)
                {
                    for (int j = 0; j < replace.Length; j++)
                    {
                        bytes[i + j] = replace[j];
                    }
                    i += search.Length - 1;
                }
            }
            return new MemoryStream(bytes);
        }
    }

    private static Regex assetMatchUrlRegex = new Regex("data-mediathumb-url=\"(.+?)\"");
    
    public async Task<Stream> GetAssetAudioContent(long assetId)
    {
        var result = await _client.GetAsync($"https://www.roblox.com/library/{assetId}/--");
        if (!result.IsSuccessStatusCode)
            throw new Exception("Asset error: " + result.StatusCode);
        var bod = await result.Content.ReadAsStringAsync();
        var match = assetMatchUrlRegex.Match(bod);
        if (!match.Success)
            throw new Exception("Audio URL match failed for assetid = " + assetId);
        var groups = match.Groups.Values.ToArray();
        if (groups.Length < 1)
            throw new Exception("No match groups for audio URL");

        var fileUrl = groups[1].Value;

        var strResult = await _client.GetAsync(fileUrl);
        return await strResult.Content.ReadAsStreamAsync();
    }

    public async Task<AvatarResponse> GetAvatar(long userId)
    {
        var result = await _client.GetAsync("https://avatar.roblox.com/v1/users/" + userId + "/avatar");
        if (!result.IsSuccessStatusCode)
            throw new Exception("Avatar error: " + result.StatusCode);
        var body = await result.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<AvatarResponse>(body);
        if (json == null)
            throw new Exception("Null avatar response from Roblox");
        return json;
    }

    public async Task<Stream> GetAssetContentFromProxy(long assetId, long? version = null)
    {
        HttpResponseMessage? result = null;
        if (version != null)
        {
            result = await robloxApiClient.GetAsync($"https://assetdelivery.roblox.com/v1/asset?id={assetId}&version={version}");
        }
        else
        {
            result = await robloxApiClient.GetAsync($"https://assetdelivery.roblox.com/v1/asset?id={assetId}");
        }
        if (!result.IsSuccessStatusCode)
            throw new Exception("Unexpected response from Roblox: " + result.StatusCode);
        if (result == null)
            throw new Exception("Null response from Roblox");
        return result.Content.ReadAsStream();
    }

    private string _csrf { get; set; } = "";
    
    public async Task<MultiGetDetailsResponse> MultiGetAssetDetails(IEnumerable<MultiGetDetailsRequestEntry> request)
    {
        var attempts = 0;
        var s = JsonSerializer.Serialize(new MultiGetDetailsRequest()
        {
            items = request,
        });
        while (true)
        {
            var msg = new HttpRequestMessage(HttpMethod.Post, "https://catalog.roblox.com/v1/catalog/items/details");
            msg.Content = new StringContent(s, Encoding.UTF8, "application/json");
            msg.Headers.Add("x-csrf-token", _csrf);
            
            var result = await _client.SendAsync(msg);
            if (result.StatusCode == HttpStatusCode.Forbidden && result.Headers.Contains("x-csrf-token"))
            {
                Writer.Info(LogGroup.RealRobloxApi, "use new csrf {0}", result.Headers.GetValues("x-csrf-token"));
                _csrf = result.Headers.GetValues("x-csrf-token").First();
                if (attempts >= 5)
                    Writer.Info(LogGroup.RealRobloxApi, "MultiGetAssetDetails 403, refreshing CSRF and retrying (attempt " + attempts + ")");
                if (attempts > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempts));
                }
                attempts++;
                continue;
            }
            var body = await result.Content.ReadAsStringAsync();

            if (!result.IsSuccessStatusCode)
                throw new Exception("Get asset details request error: " + result.StatusCode + "\n" + body);
            var json = JsonSerializer.Deserialize<MultiGetDetailsResponse>(body);
            if (json == null)
                throw new Exception("Null multi-get response from Roblox");
            return json;
        }
    }

    public async Task<BundleResponseEntry> GetBundle(long bundleId)
    {
        var url = "https://catalog.roblox.com/v1/bundles/details?bundleIds=" + bundleId; // MultiGetBundlesResponse
        var result = await _client.GetAsync(url);
        if (!result.IsSuccessStatusCode)
            throw new Exception("GetBundle error: " + bundleId + " " + result.StatusCode);
        var json = JsonSerializer.Deserialize<List<BundleResponseEntry>>(await result.Content.ReadAsStringAsync());
        if (json == null)
            throw new Exception("Null bundle response");
        if (json.Count != 1)
            throw new Exception("No bundle matches this id");
        return json[0];
    }

}