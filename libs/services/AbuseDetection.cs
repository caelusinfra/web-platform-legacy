using Dapper;
using Aisaka.Dto.Users;

namespace Aisaka.Services;

public class AbuseDetectionService : ServiceBase, IService
{
    private const string TypeIp = "ip";
    private const string TypeMac = "mac";

    public async Task<List<AbuseMatch>> RecordAndFindMatchesAsync(long userId, string? ipHash, IReadOnlyList<string> macHashes)
    {
        var matches = new List<AbuseMatch>();

        if (!string.IsNullOrEmpty(ipHash))
        {
            await UpsertAsync(TypeIp, userId, ipHash);
            var others = await FindOtherUsersAsync(TypeIp, ipHash, userId);
            if (others.Count > 0)
                matches.Add(new AbuseMatch { type = UserIdentifier.Ip, hash = ipHash, matchedUserIds = others });
        }

        foreach (var macHash in macHashes)
        {
            await UpsertAsync(TypeMac, userId, macHash);
            var others = await FindOtherUsersAsync(TypeMac, macHash, userId);
            if (others.Count > 0)
                matches.Add(new AbuseMatch { type = UserIdentifier.Mac, hash = macHash, matchedUserIds = others });
        }

        return matches;
    }

    private async Task UpsertAsync(string type, long userId, string hash)
    {
        await db.ExecuteAsync(
            $"INSERT INTO user_identifier_hash (user_id, identifier_type, hash) VALUES (:user_id, :type, :hash) " +
            $"ON CONFLICT (user_id, identifier_type, hash) DO UPDATE SET last_seen = now(), hit_count = user_identifier_hash.hit_count + 1",
            new { user_id = userId, type, hash });
    }

    private async Task<List<long>> FindOtherUsersAsync(string type, string hash, long excludeUserId)
    {
        var rows = await db.QueryAsync<long>(
            $"SELECT DISTINCT user_id FROM user_identifier_hash WHERE identifier_type = :type AND hash = :hash AND user_id <> :user_id",
            new { type, hash, user_id = excludeUserId });
        return rows.ToList();
    }

    public async Task<long> PruneExpiredAsync(TimeSpan ipRetention, TimeSpan macRetention)
    {
        var pruned = await db.ExecuteAsync(
            $"DELETE FROM user_identifier_hash WHERE identifier_type = :type AND last_seen < :cutoff",
            new { type = TypeIp, cutoff = DateTime.UtcNow.Subtract(ipRetention) });
        pruned += await db.ExecuteAsync(
            $"DELETE FROM user_identifier_hash WHERE identifier_type = :type AND last_seen < :cutoff",
            new { type = TypeMac, cutoff = DateTime.UtcNow.Subtract(macRetention) });
        return pruned;
    }

    public bool IsThreadSafe() => true;

    public bool IsReusable() => true;
}
