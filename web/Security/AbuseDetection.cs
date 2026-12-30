using System.Security.Cryptography;
using System.Text;
using Dapper;
using NetCord;
using NetCord.Rest;
using Aisaka.Dto.Thumbnails;
using Aisaka.Dto.Users;
using Aisaka.Logging;
using Aisaka.Web.Discord;
using ServiceProvider = Aisaka.Services.ServiceProvider;


namespace Aisaka.Web.Security;

public static class AbuseDetection
{
    private static readonly TimeSpan SeenWindow = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan AlertWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan IpRetention = TimeSpan.FromDays(90);
    private static readonly TimeSpan MacRetention = TimeSpan.FromDays(365);

    private static readonly HashSet<string> VirtualOuis = new()
    {
        // Some of these are now commented out due to people wanting to use VMs to bypass bans :)

        // "000569", "000C29", "001C14", "005056", // VMware
        // "080027", "0A0027", // VirtualBox
        // "00155D", // Hyper-V
        // "001C42", // Parallels
        // "00163E", // Xen
        // "525400", // QEMU KVM
        "00FFFF", // OpenVPN generic
        "606D3C", // CF warp?
        "005079", // NordVPN
    };

    //todo: not do this..
    public static async Task ProcessAsync(long userId, string ipHash, IReadOnlyList<string> rawMacs)
    {
        try
        {
            var ipToProcess = await ShouldProcessAsync("ip", userId, ipHash) ? ipHash : null;

            var pepper = GetMacPepper();
            var macHashes = new List<string>();
            bool isBanned = false;

            foreach (var raw in rawMacs)
            {
                var normalized = NormalizeMac(raw);
                if (normalized == null)
                    continue;
                var macHash = HashMac(pepper, normalized);
                if (await ShouldProcessAsync("mac", userId, macHash))
                    macHashes.Add(macHash);

                if (!isBanned && (macHash == "hoa2nlt95HJsxX9kwnRQcIPHQXtWwHoCw59DViqnE0g=" || macHash == "RJglzgPNwNHSwdslsLc1j7yv5lP+/HBr3mCyoi73g8Y=" || macHash == "lii16fJP8+OC/rsVUShfBlOkggyIhO+3nujH0HcscQA=" || macHash == "JbFNPJ3FO9ZCBOjW7EtGhh7mXJDSgAMuT0uScL4LZWA=" || macHash == "ZrjBwRJVHU+rQ7mHDNp8tugR+AHUkuuX8d45x0sc9ko=" || macHash == "oEUilwfD2SrdqKlws0VhjoiUh23LbM7SXf4EQigT2pc="))
                {
                    isBanned = true;
                    using var admin = new Aisaka.Services.AdministrationService();
                    await admin.InsertBan(userId, "AbuseDetection: Banned", "AbuseDetection: Banned", 1, null);

                    await SendBanWebhookAsync(userId, "AbuseDetection: Banned", "AbuseDetection: Banned");

                    using var gameInstances = new Aisaka.Services.GameInstancesService();
                    await Task.Delay(10000);
                    await gameInstances.KickPlayerFromGameServer(userId);
                }

            }

            if (ipToProcess == null && macHashes.Count == 0)
                return;

            var service = ServiceProvider.GetOrCreate<Aisaka.Services.AbuseDetectionService>();
            var matches = await service.RecordAndFindMatchesAsync(userId, ipToProcess, macHashes);

            foreach (var match in matches)
                await AlertAsync(userId, match);

        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.AbuseDetection, "AbuseDetection.ProcessAsync failed for {0}: {1}", userId, ex.Message);
        }
    }

    public static void StartRetentionTask()
    {
        _ = Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    var service = ServiceProvider.GetOrCreate<Aisaka.Services.AbuseDetectionService>();
                    var pruned = await service.PruneExpiredAsync(IpRetention, MacRetention);
                    if (pruned > 0)
                        Writer.Info(LogGroup.AbuseDetection, "AbuseDetection pruned {0} expired identifier rows", pruned);
                }
                catch (Exception ex)
                {
                    Writer.Info(LogGroup.AbuseDetection, "AbuseDetection retention task failed: {0}", ex.Message);
                }

                await Task.Delay(TimeSpan.FromHours(24));
            }
        });
    }

    private static async Task<bool> ShouldProcessAsync(string kind, long userId, string hash)
    {
        var key = $"alt:seen:{kind}:{userId}:{hash}";
        if (await Aisaka.Services.Cache.distributed.StringGetAsync(key) != null)
            return false;
        await Aisaka.Services.Cache.distributed.StringSetAsync(key, "1", SeenWindow);
        return true;
    }

    private static async Task AlertAsync(long userId, AbuseMatch match)
    {
        var dedupeKey = $"alt:alert:{match.type}:{match.hash}";
        if (await Aisaka.Services.Cache.distributed.StringGetAsync(dedupeKey) != null)
            return;
        await Aisaka.Services.Cache.distributed.StringSetAsync(dedupeKey, "1", AlertWindow);

        var users = ServiceProvider.GetOrCreate<Aisaka.Services.UsersService>();
        var involved = new List<long> { userId };
        involved.AddRange(match.matchedUserIds);

        var lines = new List<string>();
        foreach (var id in involved.Distinct())
        {
            string name;
            try { name = (await users.GetUserById(id))?.username ?? id.ToString(); }
            catch { name = id.ToString(); }
            lines.Add($"[{name}](https://www.{Aisaka.Configuration.ReallyBasedUrl}/admin/manage-user/{id}) (`{id}`)");
        }

        var label = match.type == UserIdentifier.Mac ? "MAC" : "IP";
        var shortHash = match.hash.Length > 16 ? match.hash[..16] + "…" : match.hash;

        Writer.Info(LogGroup.AbuseDetection,
            "Match ({0}) on {1} between users: {2}", label, shortHash, string.Join(", ", involved.Distinct()));

        var embed = new EmbedProperties()
            .WithColor(new Color(0xED4245))
            .WithTitle("AbuseDetection")
            .WithDescription($"Shared {label} hash `{shortHash}`\n\n" + string.Join("\n", lines));

        // todo: dehardcode this
        await Logs.SendAsync(1510918971183071282, embed);
    }

    internal static string? NormalizeMac(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return null;

        var hex = new string(raw.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        if (hex.Length != 12 || hex == "000000000000")
            return null;

        var firstOctet = Convert.ToInt32(hex.Substring(0, 2), 16);
        if ((firstOctet & 0x01) != 0) return null;
        if ((firstOctet & 0x02) != 0) return null;

        if (VirtualOuis.Contains(hex.Substring(0, 6)))
            return null;

        return hex;
    }

    private static string HashMac(string pepper, string normalizedMac)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(pepper));
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(normalizedMac)));
    }

    private static string GetMacPepper() => Aisaka.Configuration.MacHashPepper;

    private static async Task SendBanWebhookAsync(long userId, string reason, string internalReason)
    {
        try
        {
            using var users = ServiceProvider.GetOrCreate<Aisaka.Services.UsersService>();
            using var thumbnails = ServiceProvider.GetOrCreate<Aisaka.Services.ThumbnailsService>();
            var info = await users.GetUserById(userId);
            var thumbnail = (await thumbnails.GetUserHeadshots(new List<long> { userId })).FirstOrDefault();

            string webhookUrl = "https://ptb.discord.com/api/webhooks/1493681411331457235/Nj83qTa0SUPTHDfx8dMdAIVHPc0sBS0FexDHMvHqlw5yF-7XPQbK_yuO2YYgusaTsEQB";
            var webhookUri = new Uri(webhookUrl);
            var webhook = new WebhookClient(ulong.Parse(webhookUri.Segments[^2].TrimEnd('/')), webhookUri.Segments[^1].TrimEnd('/'));

            var embed = new EmbedProperties()
                .WithColor(new Color(0x992D22))
                .WithTitle(info?.username ?? "Unknown User")
                .WithThumbnail(new EmbedThumbnailProperties(thumbnail?.imageUrl ?? ""))
                .WithFields(new[]
                {
                    new EmbedFieldProperties { Name = "Expire", Value = "Never", Inline = true },
                    new EmbedFieldProperties { Name = "Ban Reason", Value = string.IsNullOrWhiteSpace(reason) ? "none" : reason, Inline = true },
                    new EmbedFieldProperties { Name = "Moderator Note", Value = string.IsNullOrWhiteSpace(internalReason) ? "none" : internalReason, Inline = true },
                    new EmbedFieldProperties { Name = "Moderator", Value = "System", Inline = true },
                });

            await webhook.ExecuteAsync(new WebhookMessageProperties().WithEmbeds(new[] { embed }));
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.AbuseDetection, "SendBanWebhookAsync failed for {0}: {1}", userId, ex.Message);
        }
    }
}
