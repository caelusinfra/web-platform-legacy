using Dapper;
using Aisaka.Models.Users;

namespace Aisaka.Services;

public class AdministrationService : ServiceBase
{
    private static readonly DateTimeOffset startTime = DateTimeOffset.Now;
    private static (long idle, long total) lastCpuSample;

    public async Task<dynamic> GetMachineStats()
    {
        var gcInfo = GC.GetGCMemoryInfo();
        long totalBytes = gcInfo.TotalAvailableMemoryBytes;
        long availableBytes = 0;

        // If this isn't running on linux there's something
        // wrong with you.
        try
        {
            using var reader = new System.IO.StreamReader("/proc/meminfo");
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith("MemAvailable:"))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && long.TryParse(parts[1], out long memAvailableKB))
                    {
                        availableBytes = memAvailableKB * 1024;
                        break;
                    }
                }
            }
        }
        catch
        {
            availableBytes = totalBytes - gcInfo.MemoryLoadBytes;
        }

        long usedBytes = totalBytes - availableBytes;
        double totalGB = Math.Round(totalBytes / 1024.0 / 1024.0 / 1024.0, 2);
        double usedGB = Math.Round(usedBytes / 1024.0 / 1024.0 / 1024.0, 2);
        double freeGB = Math.Round((totalBytes - usedBytes) / 1024.0 / 1024.0 / 1024.0, 2);

        double cpuUsagePercent = 0;
        try
        {
            var cpuLine = System.IO.File.ReadLines("/proc/stat").First(l => l.StartsWith("cpu "));
            var values = cpuLine.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(long.Parse).ToArray();

            long idle = values[3] + values[4];
            long total = values.Sum();

            if (lastCpuSample.total != 0 && total > lastCpuSample.total)
            {
                long totalDelta = total - lastCpuSample.total;
                long idleDelta = idle - lastCpuSample.idle;
                cpuUsagePercent = Math.Round(100.0 * (totalDelta - idleDelta) / totalDelta, 2);
            }

            lastCpuSample = (idle, total);
        }
        catch { }

        double[] loadAverage = new double[3];
        try
        {
            var parts = System.IO.File.ReadAllText("/proc/loadavg").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            loadAverage = [double.Parse(parts[0]), double.Parse(parts[1]), double.Parse(parts[2])];
        }
        catch { }

        return new
        {
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            memory = new
            {
                totalGB,
                usedGB,
                freeGB
            },
            cpu = new
            {
                usagePercent = cpuUsagePercent,
                cores = Environment.ProcessorCount,
                loadAverage = new
                {
                    oneMin = loadAverage[0],
                    fiveMin = loadAverage[1],
                    fifteenMin = loadAverage[2]
                }
            },
            serverStartTime = startTime.ToString("HH:mm:ss dd.MM.yyyy")
        };
    }

    public async Task InsertBan(long userId, string internalReason, string reason, long authorUserId, DateTime? expires)
    {
        var user = await db.QuerySingleAsync<dynamic>(
            "SELECT status FROM \"user\" WHERE id = :id",
            new { id = userId });

        if (user.status != (int)AccountStatus.Ok && user.status != (int)AccountStatus.Suppressed && user.status != (int)AccountStatus.MustValidateEmail)
            throw new Exception($"Cannot ban user with status: {user.status}");

        await db.ExecuteAsync(
            "INSERT INTO user_ban (user_id, reason, author_user_id, expired_at, internal_reason) VALUES (:user_id, :reason, :author, :expires, :internal_reason)", new
            {
                user_id = userId,
                internal_reason = internalReason,
                reason = reason,
                author = authorUserId,
                expires = expires
            });

        await db.ExecuteAsync(
            "INSERT INTO moderation_ban (user_id, actor_id, reason, internal_reason, expired_at) VALUES (:user_id, :actor_id, :reason, :internal_reason, :expires)", new
            {
                user_id = userId,
                actor_id = authorUserId,
                reason = reason,
                internal_reason = internalReason,
                expires = expires
            });

        var doesExpire = expires != null;
        var newStatus = doesExpire ? AccountStatus.Suppressed : AccountStatus.Deleted;
        await db.ExecuteAsync(
            "UPDATE \"user\" SET status = :status WHERE id = :id", new
            {
                status = (int)newStatus,
                id = userId
            });
        await db.ExecuteAsync(
            "UPDATE user_asset SET price = 0 WHERE price != 0 AND user_id = :user_id", new
            {
                user_id = userId
            });
    }
}
