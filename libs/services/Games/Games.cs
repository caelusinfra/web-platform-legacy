using Dapper;
using Aisaka.Dto;
using Aisaka.Dto.Games;
using Aisaka.Models.Assets;
using Aisaka.Models.Db;
using Aisaka.Services.Exceptions;
using Type = Aisaka.Models.Assets.Type;
using System.Text.Json;
using Aisaka.Cache;

namespace Aisaka.Services;

public class GamesService : ServiceBase, IService
{
    public async Task<long> GetMaxPlayerCount(long placeId)
    {
        var result = await db.QuerySingleOrDefaultAsync<Dto.Total>(
            "SELECT asset_place.max_player_count AS total FROM asset_place WHERE asset_id = :id LIMIT 1", new
            {
                id = placeId,
            });
        return result?.total ?? 0;
    }

    public async Task<long> GetRootPlaceId(long universeId)
    {
        var details = await MultiGetUniverseInfo(new []{universeId});
        var arr = details.ToArray();
        if (arr.Length == 0)
            throw new RobloxException(400, 0, "Invalid universe ID");
        return arr[0].rootPlaceId;
    }

    /// <summary>
    /// Universe for badge awards, DataStores, etc. <paramref name="placeId"/> is our internal place
    /// (<c>asset_place.asset_id</c>). Prefer <c>universe_asset</c>, then universe root.
    /// </summary>
    public async Task<long> GetUniverseId(long placeId)
    {
        var fromLink = await db.QuerySingleOrDefaultAsync<long?>(
            "SELECT universe_id FROM universe_asset WHERE asset_id = :id LIMIT 1",
            new { id = placeId });
        if (fromLink is > 0)
            return fromLink.Value;

        var rootUniverse = await db.QuerySingleOrDefaultAsync<long?>(
            "SELECT id FROM universe WHERE root_asset_id = :id LIMIT 1",
            new { id = placeId });
        if (rootUniverse is > 0)
            return rootUniverse.Value;

        throw new RobloxException(400, 0, "Invalid place ID");
    }
    
    public async Task<IEnumerable<MultiGetUniverseEntry>> MultiGetUniverseInfo(IEnumerable<long> universeIds)
    {
        var ids = universeIds.ToArray();
        if (!ids.Any())
            return Array.Empty<MultiGetUniverseEntry>();
        
        var build = new SqlBuilder();
        var temp = build.AddTemplate(
            "SELECT universe.id, universe.root_asset_id as rootPlaceId, universe.game_avatar_type as universeAvatarType, asset.name, asset.description, asset.asset_genre as genre, asset.created_at as created, asset.updated_at as updated, asset_place.max_player_count as maxPlayers, asset_place.visit_count as visits, asset_place.is_vip_enabled as createVipServersAllowed, asset.price_robux as price, asset.creator_id as creatorId, asset.creator_type as creatorType, (SELECT COUNT(*) FROM asset_server_player WHERE asset_id = universe.root_asset_id) AS playing, (case when \"asset\".creator_type = 1 then \"user\".username else \"group\".name end) as creatorName FROM universe INNER JOIN asset ON asset.id = universe.root_asset_id INNER JOIN asset_place ON asset_place.asset_id = universe.root_asset_id LEFT JOIN \"group\" ON \"group\".id = asset.creator_id LEFT JOIN \"user\" ON \"user\".id = asset.creator_id /**where**/ LIMIT 1000");
        build.Where("universe.id = ANY(:ids)", new { ids });

        var result = (await db.QueryAsync<MultiGetUniverseEntry>(temp.RawSql, temp.Parameters)).ToList();
        using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);

        var favoritesByPlace = await assets.MultiCountFavorites(result.Select(c => c.rootPlaceId));
        foreach (var entry in result)
        {
            entry.favoritedCount = favoritesByPlace.GetValueOrDefault(entry.rootPlaceId);
        }
        return result;
    }

    public async Task<PlayEntry?> GetOldestPlay(long userId)
    {
        var oldest = await db.QuerySingleOrDefaultAsync<PlayEntry?>(
            "SELECT created_at as createdAt, ended_at as endedAt, asset_id as placeId FROM asset_play_history WHERE user_id = :user_id ORDER BY created_at LIMIT 1", new
            {
                user_id = userId,
            });
        return oldest;
    }

    public async Task<long> GetRobloxPlaceIdForPlace(long placeId)
    {
        var result = await db.QuerySingleOrDefaultAsync<long>(
            "SELECT roblox_place_id FROM asset_place WHERE asset_id = :id LIMIT 1", new
            {
                id = placeId,
            });
        return result;
    }

    public async Task<IEnumerable<GamesForCreatorDevelop>> GetGamesForTypeDevelop(CreatorType creatorType, long creatorId, string username, int limit,
        int offset, string? sort, string? accessFilter)
    {
        var qu = await db.QueryAsync<GamesForCreatorEntryDb>(
            @"SELECT u.id, a.name, a.description,
            u.root_asset_id as rootAssetId,
            u.is_public as isPublic,
            ap.visit_count as visitCount,
            a.created_at as created,
            a.updated_at as updated
            FROM universe AS u
            INNER JOIN asset a ON a.id = u.root_asset_id
            INNER JOIN asset_place ap ON ap.asset_id = u.root_asset_id
            WHERE u.creator_type = :type AND u.creator_id = :id
            LIMIT :limit OFFSET :offset",
            new
            {
                type = creatorType,
                id = creatorId,
                limit,
                offset,
            });
        return qu.Select(c => new GamesForCreatorDevelop()
        {
            id = c.id,
            name = c.name,
            description = c.description,
            rootPlaceId = c.rootAssetId,
            isActive = true,
            privacyType = PrivacyType.Public,
            creatorType = (int)creatorType,
            creatorTargetId = creatorId,
            creatorName = username,
            created = c.created,
            updated = c.updated,
        });
    }

    public async Task<IEnumerable<MultiGetUniverseEntry>> GetEditableUniversesForUser(long userId)
    {
        var result = await db.QueryAsync<dynamic>(
            "SELECT id FROM universe WHERE creator_id = :user_id", new
            {
                user_id = userId,
            });

        return await MultiGetUniverseInfo(result.Select(r => (long)r.id));
    }
    public async Task<IEnumerable<PlayEntry>> GetRecentGamePlays(long userId, TimeSpan period)
    {
        var date = DateTime.UtcNow.Subtract(period);
        return await db.QueryAsync<PlayEntry>(
            "SELECT created_at as createdAt, ended_at as endedAt, asset_id as placeId FROM asset_play_history WHERE user_id = :user_id AND created_at >= :t", new
            {
                t = date,
                user_id = userId,
            });
    }

    public async Task CanManageUniverse(long userId, long universeId)
    {
        var universe = await db.QuerySingleOrDefaultAsync<Dto.Total>(
            "SELECT COUNT(*) AS total FROM universe WHERE id = :id", new
            {
                id = universeId,
            });

        if (universe?.total == 0)
        {
            throw new RecordNotFoundException("Universe does not exist.");
        }

        var creatorCheck = await db.QuerySingleOrDefaultAsync<Dto.Total>(
            "SELECT COUNT(*) AS total FROM universe WHERE id = :id AND creator_id = :userId", new
            {
                id = universeId,
                userId,
            });

        if (creatorCheck?.total > 0)
        {
            return;
        }

        var permissionCheck = await db.QuerySingleOrDefaultAsync<Dto.Total>(
            "SELECT COUNT(*) AS total FROM asset_permission WHERE universe_id = :universeId AND user_id = :userId AND permission_type = 1", new
            {
                universeId,
                userId,
            });

        if (permissionCheck?.total == 0)
        {
            throw new PermissionException(universeId, userId);
        }
    }

    public async Task<List<UniversePermission>> GetPermissions(long universeId)
    {
        var permissions = await db.QueryAsync<UniversePermission>(
            @"SELECT user_id, 
                    CASE permission_type 
                        WHEN 0 THEN 'Play' 
                        WHEN 1 THEN 'Edit' 
                    END AS permission 
            FROM asset_permission 
            WHERE universe_id = :universeId", new
            {
                universeId,
            });

        return permissions.ToList();
    }

    public async Task<IEnumerable<long>> GetRecentGames(long userId, int limit)
    {
        var result = await db.QueryAsync(
            "SELECT asset_play_history.id, asset_id FROM asset_play_history INNER JOIN asset ON asset.id = asset_play_history.asset_id WHERE user_id = :user_id AND asset.moderation_status = :mod_status ORDER BY asset_play_history.id DESC", new
            {
                user_id = userId,
                mod_status = ModerationStatus.ReviewApproved,
            });

        return result.Select(c => (long) c.asset_id).Distinct().Take(limit);
    }

    public async Task<int> GetPlayerCount(long placeId)
    {
        var query = await db.QuerySingleOrDefaultAsync<Total>(
            "select count(*) as total FROM asset_server_player WHERE asset_server_player.asset_id = :id", new
            {
                id = placeId,
            });
        return query.total;
    }
    
    public async Task<int> GetVisitCount(long placeId)
    {
        var query = await db.QuerySingleOrDefaultAsync<Total>(
            "select asset_place.visit_count AS total FROM asset_place WHERE asset_place.asset_id = :id", new
            {
                id = placeId,
            });
        return query.total;
    }

    // TODO (paranoia) 7/3/2026
    // We should rewrite this to use internal functions like GetPlayerCount...
    public async Task<IEnumerable<GameListEntry>> GetGamesList(long? contextUserId, string? sortToken, int maxRows, Genre? genre, string? keyword)
    {
        if (maxRows is <= 0 or > 100) maxRows = 50;

        var cacheable = !string.Equals(sortToken, "recent", StringComparison.OrdinalIgnoreCase);
        using var gamesListCache = ServiceProvider.GetOrCreate<GetGamesListCache>();
        var cacheKey = $"{sortToken}:{maxRows}:{genre}:{keyword}";
        if (cacheable)
        {
            var (exists, cached) = gamesListCache.Get(cacheKey);
            if (exists && cached != null)
                return cached;
        }

        var query = new SqlBuilder();
        var temp = query.AddTemplate(
            "SELECT asset.creator_id as creatorId, asset.creator_type as creatorTypeId, universe_asset.universe_id as universeId, asset.name, asset.id as placeId, asset.description as gameDescription, asset.asset_genre as genre, " +
            "COALESCE(player_counts.playerCount, 0) as playerCount, COALESCE(favorite_counts.favorite_count, 0) as favorite_count, " +
            "(case when asset.creator_type = 1 then \"user\".username else \"group\".name end) as creatorName, asset_place.visit_count as visitCount, " +
            "COALESCE(upvotes.totalUpVotes, 0) as totalUpVotes, COALESCE(downvotes.totalDownVotes, 0) as totalDownVotes " +
            "FROM asset " +
            "INNER JOIN universe_asset ON universe_asset.asset_id = asset.id " +
            "INNER JOIN asset_place ON asset_place.asset_id = asset.id " +
            "LEFT JOIN \"group\" ON \"group\".id = asset.creator_id AND asset.creator_type = 2 " +
            "LEFT JOIN \"user\" ON \"user\".id = asset.creator_id AND asset.creator_type = 1 " +
            "LEFT JOIN (SELECT asset_id, COUNT(*) as playerCount FROM asset_server_player GROUP BY asset_id) player_counts ON player_counts.asset_id = asset.id " +
            "LEFT JOIN (SELECT asset_id, COUNT(*) as favorite_count FROM asset_favorite GROUP BY asset_id) favorite_counts ON favorite_counts.asset_id = asset_place.asset_id " +
            "LEFT JOIN (SELECT asset_id, COUNT(*) as totalUpVotes FROM asset_vote WHERE type = :upvote GROUP BY asset_id) upvotes ON upvotes.asset_id = asset_place.asset_id " +
            "LEFT JOIN (SELECT asset_id, COUNT(*) as totalDownVotes FROM asset_vote WHERE type = :downvote GROUP BY asset_id) downvotes ON downvotes.asset_id = asset_place.asset_id " +
            "/**where**/ /**orderby**/ LIMIT :limit",
            new
            {
                limit = maxRows,
                upvote = AssetVoteType.Upvote,
                downvote = AssetVoteType.Downvote,
            });
        // wheres that apply to all filters
        query.Where("asset.moderation_status = :mod_status", new
        {
            mod_status = ModerationStatus.ReviewApproved,
        });
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query.Where("asset.name ILIKE :keyword", new
            {
                keyword = keyword + "%",
            });
        }
        
        if (genre != null && genre != Genre.All && Enum.IsDefined(genre.Value))
        {
            query.Where("asset.asset_genre = :genre", new
            {
                genre = (int) genre,
            });
        }

        List<long>? sortOrder = null;
        var sortRequired = true;
        switch (sortToken?.ToLower())
        {
            case "recent":
                if (contextUserId is 0 or null)
                    throw new RobloxException(401, 0, "Unauthorized");
                
                sortOrder = (await GetRecentGames(contextUserId.Value, maxRows)).ToList();
                if (sortOrder.Count > 0)
                    query.Where("asset.id = ANY(:recentIds)", new { recentIds = sortOrder });
                break;
            case "recentlyupdated":
                query.OrderBy("asset.updated_at DESC");
                sortRequired = false;
                break;
            case "recentlycreated":
                query.OrderBy("asset.created_at DESC");
                sortRequired = false;
                break;
            case "mostfavorited":
                // query.Where("");
                query.OrderBy("favorite_count DESC");
                sortRequired = false;
                break;
            default:
                // popular and default are same
                query.OrderBy("playerCount DESC, asset_place.visit_count DESC");
                break;
        }

        var result = await db.QueryAsync<GameListEntry>(temp.RawSql, temp.Parameters);
        // If required, use custom sort
        if (sortOrder != null)
        {
            var byPlaceId = new Dictionary<long, GameListEntry>();
            foreach (var row in result)
                byPlaceId.TryAdd(row.placeId, row);

            var newResults = new List<GameListEntry>();
            foreach (var id in sortOrder)
            {
                if (byPlaceId.TryGetValue(id, out var row))
                    newResults.Add(row);
            }

            result = newResults;
        }
        else if (sortRequired)
        {
            // Try to sort by highest player count - should be done by sql but I can't test it right now
            var newResults = result.ToList();
            newResults.Sort((a, b) =>
            {
                return a.playerCount > b.playerCount ? -1 : a.playerCount == b.playerCount ? 
                    (a.visitCount > b.visitCount ? -1 : a.visitCount == b.visitCount ? 0 : 1) 
                    : 1;
            });
            result = newResults;
        }

        if (cacheable)
            gamesListCache.Set(cacheKey, result);

        return result;
    }

    public async Task SetMaxPlayerCount(long placeId, int maxPlayerCount)
    {
        if (maxPlayerCount < 1)
            throw new RobloxException(400, 0, "Max player count cannot be below 1");
        if (maxPlayerCount > 100)
            throw new RobloxException(400, 0, "Max player count cannot exceed 100");
        
        await db.ExecuteAsync("UPDATE asset_place SET max_player_count = :max WHERE asset_id = :id", new
        {
            id = placeId,
            max = maxPlayerCount,
        });
    }

    public async Task SetMorphType(long placeId, UniverseAvatarType morphType)
    {
        var universeId = await GetUniverseId(placeId);
        await db.ExecuteAsync("UPDATE universe SET game_avatar_type = :type WHERE id = :id", new
        {
            id = universeId,
            type = (int)morphType,
        });
    }

    public async Task<IEnumerable<PlaceEntry>> MultiGetPlaceDetails(IEnumerable<long> placeIds)
    {
        var ids = placeIds.Distinct().ToArray();
        if (ids.Length == 0)
            return ArraySegment<PlaceEntry>.Empty;

        var query = new SqlBuilder();
        var temp = query.AddTemplate(
        @"SELECT 
            asset.id as universeRootPlaceId,
            asset.creator_id as builderId,
            asset.creator_type as builderType,
            universe_asset.universe_id as universeId,
            universe.game_avatar_type as universeAvatarType,
            asset.name,
            asset.id as placeId,
            asset.description as description,
            asset.asset_genre as genre,
            COALESCE(player_counts.playerCount, 0) as playerCount,
            (case
                when ""asset"".creator_type = 1 then ""user"".username
                else ""group"".name
            end) as builder,
            asset.created_at as created,
            asset.updated_at as updated,
            asset_place.max_player_count as maxPlayerCount,
            asset.asset_genre as genre,
            asset.moderation_status as moderationStatus
        FROM asset
        INNER JOIN universe_asset ON universe_asset.asset_id = asset.id
        INNER JOIN asset_place ON asset_place.asset_id = asset.id
        LEFT JOIN universe ON universe.root_asset_id = asset.id
        LEFT JOIN ""group"" ON ""group"".id = asset.creator_id AND asset.creator_type = 2
        LEFT JOIN ""user"" ON ""user"".id = asset.creator_id AND asset.creator_type = 1
        LEFT JOIN (SELECT asset_id, COUNT(*) as playerCount FROM asset_server_player GROUP BY asset_id) player_counts ON player_counts.asset_id = asset.id
        /**where**/ /**orderby**/
        LIMIT 100");
        query.Where("asset.asset_type = :placeType AND asset.id = ANY(:ids)", new { placeType = (int) Type.Place, ids });

        return await db.QueryAsync<PlaceEntry>(temp.RawSql, temp.Parameters);
    }

    public async Task<IEnumerable<GamesForCreatorEntry>> GetGamesForType(CreatorType creatorType, long creatorId, int limit,
        int offset, string? sort, string? accessFilter)
    {
        var qu = await db.QueryAsync<GamesForCreatorEntryDb>(
            "SELECT u.id, a.name, a.description, u.root_asset_id as rootAssetId, ap.visit_count as visitCount, a.created_at as created, a.updated_at as updated FROM universe AS u INNER JOIN asset a ON a.id = u.root_asset_id INNER JOIN asset_place ap ON ap.asset_id = u.root_asset_id WHERE u.creator_type = :type AND u.creator_id = :id LIMIT :limit OFFSET :offset", new
            {
                type = creatorType,
                id = creatorId,
                limit,
                offset,
            });
        return qu.Select(c => new GamesForCreatorEntry()
        {
            id = c.id,
            created = c.created,
            description = c.description,
            name = c.name,
            placeVisits = c.visitCount,
            rootPlace = new()
            {
                id = c.rootAssetId,
            },
            updated = c.updated,
        });
    }

    public async Task<IEnumerable<GameMediaEntry>> GetGameMedia(long placeId)
    {
        var media = (await db.QueryAsync<GameMediaEntry>(
            @"SELECT asset_type as assetType, media_asset_id as imageId, media_video_hash as videoHash,
                     media_video_title as videoTitle, is_approved as approved
              FROM asset_media WHERE asset_id = :id",
            new { id = placeId })).ToList();

        long? universeId = await db.QuerySingleOrDefaultAsync<long?>(
            "SELECT universe_id FROM universe_asset WHERE asset_id = :id LIMIT 1",
            new { id = placeId });
        if (universeId == null)
        {
            universeId = await db.QuerySingleOrDefaultAsync<long?>(
                "SELECT id FROM universe WHERE root_asset_id = :id LIMIT 1",
                new { id = placeId });
        }

        if (universeId != null)
        {
            using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);
            foreach (var thumb in await assets.ListApprovedUniverseThumbnails(universeId.Value))
            {
                if (string.IsNullOrEmpty(thumb.contentUrl)) continue;
                media.Add(new GameMediaEntry
                {
                    assetType = Type.Image,
                    imageUrl = thumb.contentUrl,
                    approved = true,
                });
            }
        }

        return media;
    }

    public async Task AddPlaceInUniverse(long universeId, long placeId)
    {
        await InsertAsync("universe_asset", new
            {
                asset_id = placeId,
                universe_id = universeId,
            });
    }

    public async Task<CreateUniverseResponse> CreateUniverse(long rootPlaceId)
    {
        return await InTransaction(async _ =>
        {
            var creatorInfo =
                await db.QuerySingleOrDefaultAsync("SELECT creator_id, creator_type FROM asset WHERE id = :id",
                    new {id = rootPlaceId});
            var uni = await InsertAsync("universe", new
            {
                root_asset_id = rootPlaceId,
                is_public = true,
                creator_id = (long) creatorInfo.creator_id,
                creator_type = (int) creatorInfo.creator_type,
            });
            await InsertAsync("universe_asset", new
            {
                asset_id = rootPlaceId,
                universe_id = uni,
            });
            // TODO: seed a default universe media thumbnail here (insert a universe_thumbnail row
            // with a default placeholder content_url, is_auto_generated = false, approved) so every
            // new universe has a thumbnail until the user uploads their own. Covers all creation
            // paths since signup / internal create-place / admin create-game all call CreateUniverse.
            return new CreateUniverseResponse()
            {
                universeId = uni,
            };
        });
    }

    /// <summary>
    /// List game passes attached to a universe.
    /// <paramref name="includeNotForSale"/> = true returns rows where <c>is_for_sale</c> is
    /// false (creator view, e.g. develop page); default false is the public storefront view.
    /// <paramref name="viewerUserId"/> is used to mark each row's <c>isOwned</c> via
    /// <c>user_asset</c>; pass null for unauthenticated requests.
    /// </summary>
    public async Task<IEnumerable<UniverseGamePassEntry>> GetGamePassesForUniverse(long universeId, int limit,
        int offset, long? viewerUserId, SortOrder? sort, bool includeNotForSale = false)
    {
        var orderDir = sort == SortOrder.Desc ? "DESC" : "ASC";
        var sql = @"SELECT
                a.id              AS id,
                a.name            AS name,
                agp.price_robux   AS priceRobux,
                agp.is_for_sale   AS isForSale,
                agp.sales         AS sales,
                a.updated_at      AS updated,
                a.created_at      AS created,
                CASE WHEN :viewerUserId IS NULL THEN FALSE
                     ELSE EXISTS (
                         SELECT 1 FROM user_asset ua
                         WHERE ua.user_id = :viewerUserId AND ua.asset_id = a.id
                     )
                END AS isOwned
            FROM asset_gamepass AS agp
            INNER JOIN asset AS a ON a.id = agp.asset_id
            WHERE agp.universe_id = :universeId
              AND (:includeNotForSale OR agp.is_for_sale = TRUE)
            ORDER BY a.id " + orderDir + @"
            LIMIT :limit OFFSET :offset";

        var rows = await db.QueryAsync<GamePassSqlRow>(sql, new
        {
            universeId,
            viewerUserId,
            includeNotForSale,
            limit,
            offset,
        });

        return rows.Select(r => new UniverseGamePassEntry
        {
            id = r.id,
            name = r.name,
            displayName = r.name,
            productId = r.id,
            price = r.priceRobux,
            isForSale = r.isForSale,
            isOwned = r.isOwned,
            sales = r.sales,
            updated = r.updated,
            created = r.created,
        });
    }

    /// <summary>
    /// Single-row lookup for the game-pass details endpoint.
    /// Returns null if the asset has no <c>asset_gamepass</c> row (i.e. not a real game pass).
    /// </summary>
    public async Task<GamePassDetails?> GetGamePassDetails(long assetId)
    {
        var row = await db.QuerySingleOrDefaultAsync<GamePassDetailsRow>(
            @"SELECT agp.asset_id AS assetId, agp.universe_id AS universeId
              FROM asset_gamepass AS agp
              WHERE agp.asset_id = :assetId
              LIMIT 1",
            new { assetId });
        if (row == null) return null;
        return new GamePassDetails
        {
            assetId = row.assetId,
            universeId = row.universeId,
        };
    }

    private class GamePassSqlRow
    {
        public long id { get; set; }
        public string name { get; set; } = "";
        public int priceRobux { get; set; }
        public bool isForSale { get; set; }
        public int sales { get; set; }
        public DateTime updated { get; set; }
        public DateTime created { get; set; }
        public bool isOwned { get; set; }
    }

    private class GamePassDetailsRow
    {
        public long assetId { get; set; }
        public long universeId { get; set; }
    }

    public async Task<IEnumerable<UniversePlaceEntry>> GetUniversePlaces(long universeId, int pageCursor, int pageSize)
    {
        if (pageSize is <= 0 or > 100) pageSize = 10;

        return await db.QueryAsync<UniversePlaceEntry>(
            @"SELECT asset.id as id, asset.name, asset.description, 'Place' as type,
                     asset.created_at as created, asset.updated_at as updated
              FROM universe_asset
              INNER JOIN asset ON asset.id = universe_asset.asset_id
              WHERE universe_asset.universe_id = :universeId
              ORDER BY asset.id
              LIMIT :limit OFFSET :offset",
            new { universeId, limit = pageSize, offset = pageCursor });
    }

    public async Task<int> GetUniverseBadgeCount(long universeId)
    {
        var count = await db.QuerySingleAsync<long>(
            "SELECT COUNT(*) FROM asset_badge WHERE universe_id = :id",
            new
            {
                id = universeId,
            });
        return (int)count;
    }

    public bool IsThreadSafe()
    {
        return true;
    }

    public bool IsReusable()
    {
        return false;
    }
}