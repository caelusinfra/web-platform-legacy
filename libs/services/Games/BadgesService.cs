using Dapper;
using Aisaka.Dto.Games;
using Aisaka.Models.Assets;
using Aisaka.Models.Db;
using Aisaka.Services.Exceptions;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Services;

public class BadgesService : ServiceBase, IService
{
    private sealed class AssetBadgeLink
    {
        public long universe_id { get; set; }
        public bool enabled { get; set; }
    }

    private sealed class BadgeInfoRow
    {
        public long asset_id { get; set; }
        public long universe_id { get; set; }
        public bool enabled { get; set; }
    }

    private sealed class BadgeSqlRow
    {
        public long id { get; set; }
        public string name { get; set; } = "";
        public string? description { get; set; }
        public bool enabled { get; set; }
        public long awardedCount { get; set; }
        public DateTime created { get; set; }
        public DateTime updated { get; set; }
        public ModerationStatus moderationStatus { get; set; }
        public long pastDayAwardedCount { get; set; }
        public long pastDayUniverseVisitors { get; set; }
        public long? universeId { get; set; }
        public long? rootPlaceId { get; set; }
        public string? universeName { get; set; }
    }

    private static decimal WinRate(long pastDayAwarded, long pastDayVisitors)
    {
        if (pastDayVisitors == 0 || pastDayAwarded == 0) return 0;
        return Math.Round((decimal)pastDayAwarded / pastDayVisitors * 100, 1);
    }

    private static BadgeAssetDetails ToDetails(BadgeSqlRow c, MultiGetUniverseEntry uniForUniverseList)
    {
        var enabled = c.enabled && c.moderationStatus == ModerationStatus.ReviewApproved;
        return new BadgeAssetDetails
        {
            id = c.id,
            name = c.name,
            description = c.description ?? "",
            displayName = c.name,
            displayDescription = c.description ?? "",
            enabled = enabled,
            iconImageId = c.id,
            displayIconImageId = c.id,
            moderationStatus = c.moderationStatus,
            created = c.created,
            updated = c.updated,
            statistics = new BadgeStatistics
            {
                awardedCount = c.awardedCount,
                pastDayAwardedCount = c.pastDayAwardedCount,
                winRatePercentage = WinRate(c.pastDayAwardedCount, c.pastDayUniverseVisitors),
            },
            awardingUniverse = new BadgeAwardingUniverse
            {
                id = uniForUniverseList.id,
                name = uniForUniverseList.name,
                rootPlaceId = uniForUniverseList.rootPlaceId,
            },
        };
    }

    private static BadgeAssetDetails ToDetails(BadgeSqlRow c, long universeId, string universeName, long rootPlaceId)
    {
        var enabled = c.enabled && c.moderationStatus == ModerationStatus.ReviewApproved;
        return new BadgeAssetDetails
        {
            id = c.id,
            name = c.name,
            description = c.description ?? "",
            displayName = c.name,
            displayDescription = c.description ?? "",
            enabled = enabled,
            iconImageId = c.id,
            displayIconImageId = c.id,
            moderationStatus = c.moderationStatus,
            created = c.created,
            updated = c.updated,
            statistics = new BadgeStatistics
            {
                awardedCount = c.awardedCount,
                pastDayAwardedCount = c.pastDayAwardedCount,
                winRatePercentage = WinRate(c.pastDayAwardedCount, c.pastDayUniverseVisitors),
            },
            awardingUniverse = new BadgeAwardingUniverse
            {
                id = universeId,
                name = universeName,
                rootPlaceId = rootPlaceId,
            },
        };
    }

    public async Task<IEnumerable<BadgeAssetDetails>> GetBadgesForUniverse(MultiGetUniverseEntry universe, int limit,
        int offset, SortOrder? sort)
    {
        var qu = await db.QueryAsync<BadgeSqlRow>(
            @"SELECT a.id, a.name, a.description, ab.enabled,
    (
        SELECT COUNT(*) FROM user_asset AS ua
        WHERE ua.asset_id = a.id
    ) as awardedCount,
    (
        SELECT COUNT(*) FROM user_asset AS ua
        WHERE ua.asset_id = a.id
        AND ua.updated_at >= NOW() - INTERVAL '1 day'
    ) as pastDayAwardedCount,
    a.created_at as created,
    a.moderation_status as moderationStatus,
    a.updated_at as updated,
    (
        SELECT COUNT(*) FROM asset_play_history AS aph
        WHERE aph.asset_id = :rootPlaceId   
        AND aph.created_at >= NOW() - INTERVAL '1 day'
    ) as pastDayUniverseVisitors
    FROM asset AS a
    INNER JOIN asset_badge ab ON ab.asset_id = a.id
    WHERE ab.universe_id = :universeId
    ORDER BY a.id " + (sort == SortOrder.Desc ? "DESC" : "ASC") + @"
    LIMIT :limit OFFSET :offset",
            new { universe.rootPlaceId, universeId = universe.id, limit, offset });

        return qu.Select(c => ToDetails(c, universe));
    }

    public async Task<IEnumerable<BadgeAssetDetails>> GetBadgesForUser(long userId, int limit, int offset,
        SortOrder? sort)
    {
        var sql = @"
        WITH recent_badge_awards AS (
            SELECT ua.asset_id, COUNT(*) AS pastDayAwardedCount
            FROM user_asset ua
            WHERE ua.updated_at >= NOW() - INTERVAL '1 day'
            GROUP BY ua.asset_id
        ),
        recent_universe_visitors AS (
            SELECT uv.root_asset_id, COUNT(*) AS pastDayUniverseVisitors
            FROM asset_play_history aph
            JOIN universe uv ON uv.root_asset_id = aph.asset_id
            WHERE aph.created_at >= NOW() - INTERVAL '1 day'
            GROUP BY uv.root_asset_id
        )
        SELECT 
            a.id,
            a.name,
            a.description,
            ab.enabled,
            (SELECT COUNT(*) FROM user_asset ua2 WHERE ua2.asset_id = a.id) AS awardedCount,
            a.created_at AS created,
            a.moderation_status AS moderationStatus,
            ab.universe_id AS universeId,
            uv.root_asset_id AS rootPlaceId,
            a.updated_at AS updated,
            COALESCE(rba.pastDayAwardedCount, 0) AS pastDayAwardedCount,
            COALESCE(ruv.pastDayUniverseVisitors, 0) AS pastDayUniverseVisitors,
            ass.name AS universeName
        FROM asset a
        INNER JOIN asset_badge ab ON ab.asset_id = a.id
        INNER JOIN user_asset ua ON ua.asset_id = a.id AND ua.user_id = :userId
        INNER JOIN universe uv ON uv.id = ab.universe_id
        LEFT JOIN asset ass ON ass.id = uv.root_asset_id
        LEFT JOIN recent_badge_awards rba ON rba.asset_id = a.id
        LEFT JOIN recent_universe_visitors ruv ON ruv.root_asset_id = uv.root_asset_id
        ORDER BY a.created_at " + (sort == SortOrder.Desc ? "DESC" : "ASC") + @"
        LIMIT :limit OFFSET :offset;
    ";

        var rows = await db.QueryAsync<BadgeSqlRow>(sql, new
        {
            userId,
            limit,
            offset,
        });

        return rows.Select(c => ToDetails(c, c.universeId!.Value, c.universeName ?? "", c.rootPlaceId!.Value));
    }

    public async Task<IEnumerable<BadgeAssetDetails>> GetBadgeInfoExtended(long assetId, MultiGetUniverseEntry universe,
        int limit, int offset, SortOrder? sort)
    {
        var qu = await db.QueryAsync<BadgeSqlRow>(
            @"SELECT a.id, a.name, a.description, ab.enabled,
            (
                SELECT COUNT(*) FROM user_asset AS ua
                WHERE ua.asset_id = a.id
            ) as awardedCount,
            a.created_at as created,
            a.moderation_status as moderationStatus,
            a.updated_at as updated,
            (
                SELECT COUNT(*) FROM user_asset AS ua
                                WHERE ua.asset_id = a.id
                                AND ua.updated_at >= NOW() - INTERVAL '1 day'
            ) as pastDayAwardedCount,
            (
                SELECT COUNT(*) FROM asset_play_history as aph
                                WHERE aph.asset_id = :rootPlaceId   
                                AND aph.created_at >= NOW() - INTERVAL '1 day'
            ) as pastDayUniverseVisitors
            FROM asset AS a
            INNER JOIN asset_badge ab ON ab.asset_id = a.id
            WHERE a.id = :assetId
            LIMIT :limit OFFSET :offset",
            new
            {
                assetId,
                rootPlaceId = universe.rootPlaceId,
                limit,
                offset,
            });
        return qu.Select(c => ToDetails(c, universe));
    }

    public async Task<IEnumerable<BadgeAwardDate>> GetUserBadgeAwardedDates(long userId, long[] badgeIds)
    {
        if (badgeIds.Length == 0) return Array.Empty<BadgeAwardDate>();
        return await db.QueryAsync<BadgeAwardDate>(
            @"SELECT 
            ua.updated_at as awardedDate,
            ab.asset_id as badgeId
            FROM asset_badge AS ab
            INNER JOIN user_asset ua ON ua.asset_id = ab.asset_id
            WHERE ua.user_id = :userId AND ab.asset_id = ANY(:badgeIds)
            LIMIT 1000",
            new { userId, badgeIds });
    }

    public async Task<BadgeDetails?> GetBadgeInfo(long assetId)
    {
        var row = await db.QuerySingleOrDefaultAsync<BadgeInfoRow>(
            @"SELECT ab.asset_id, ab.universe_id, ab.enabled
            FROM asset_badge AS ab
            WHERE ab.asset_id = :assetId
            LIMIT 1",
            new { assetId });

        if (row == null)
            return null;

        using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);
        var modStatus = await assets.GetAssetModerationStatus(assetId);
        return new BadgeDetails
        {
            assetId = row.asset_id,
            universeId = row.universe_id,
            enabled = row.enabled && modStatus == ModerationStatus.ReviewApproved,
        };
    }

    public async Task UpdateBadge(long badgeId, bool enabled)
    {
        await db.ExecuteAsync("UPDATE asset_badge SET enabled = :enabled WHERE asset_id = :badgeId", new
        {
            badgeId,
            enabled,
        });
    }

    /// <summary>
    /// Awards a game badge (creates user_asset). Caller must enforce RCC / game server auth.
    /// </summary>
    public async Task AwardBadgeToUser(long userId, long badgeAssetId, long placeId)
    {
        using var games = ServiceProvider.GetOrCreate<GamesService>(this);
        using var users = ServiceProvider.GetOrCreate<UsersService>(this);
        using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);

        await users.GetUserById(userId);

        Aisaka.Dto.Assets.MultiGetEntry catalog;
        try
        {
            catalog = await assets.GetAssetCatalogInfo(badgeAssetId);
        }
        catch (RecordNotFoundException)
        {
            return;
        }

        if (catalog.assetType != Type.Badge)
            throw new RobloxException(RobloxException.BadRequest, 0, "Badge does not exist.");

        var universeId = await games.GetUniverseId(placeId);
        var uni = (await games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
        if (uni == null)
            throw new RobloxException(RobloxException.BadRequest, 0, "Invalid place.");

        var badgeLink = await db.QuerySingleOrDefaultAsync<AssetBadgeLink>(
            "SELECT universe_id, enabled FROM asset_badge WHERE asset_id = :id LIMIT 1",
            new { id = badgeAssetId });
        if (badgeLink == null)
            throw new RobloxException(RobloxException.BadRequest, 0, "Badge is invalid or does not exist");

        var badgeUniverseId = badgeLink.universe_id;
        var abEnabled = badgeLink.enabled;
        var modStatus = await assets.GetAssetModerationStatus(badgeAssetId);
        var effectiveEnabled = abEnabled && modStatus == ModerationStatus.ReviewApproved;
        if (!effectiveEnabled)
            throw new RobloxException(RobloxException.BadRequest, 8, "The badge is disabled.");

        if (badgeUniverseId != universeId)
            throw new RobloxException(RobloxException.Forbidden, 8, "The place doesn't have permission to award the badge.");

        if ((await users.GetUserAssets(userId, badgeAssetId)).Any())
            throw new RobloxException(RobloxException.BadRequest, 0, "User already owns the badge");

        await users.CreateUserAsset(userId, badgeAssetId);
    }

    public bool IsThreadSafe() => true;

    public bool IsReusable() => false;
}
