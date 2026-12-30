using System.IO;
using System.Security.Cryptography;
using Dapper;
using Aisaka.Dto.Games;
using Aisaka.Dto.Thumbnails;
using Aisaka.Logging;
using Aisaka.Models.Assets;
using Aisaka.Models.Thumbnails;
using Aisaka.Rendering;
using Aisaka.Services.Exceptions;

namespace Aisaka.Services;

public partial class AssetsService
{
    private const int MaxUniverseThumbnails = 10;
    private const int GameThumbnailWidth = 768;
    private const int GameThumbnailHeight = 432;

    public async Task<IReadOnlyList<UniverseThumbnailDevelopEntry>> ListUniverseThumbnails(long universeId)
    {
        var rows = await db.QueryAsync<UniverseThumbnailDbRow>(@"
                SELECT id, universe_id, content_url, moderation_status, sort_order, is_auto_generated, created_at, updated_at
                FROM universe_thumbnail
                WHERE universe_id = :universeId
                ORDER BY sort_order ASC, id ASC",
            new { universeId });

        return rows.Select(MapDevelopEntry).ToList();
    }

    /// <summary>Roblox-style upload: wide game thumbnail on the universe, pending moderation.</summary>
    public async Task<long> AddUniverseThumbnail(long universeId, Stream thumbnailStream)
    {
        await EnsureUniverseExists(universeId);

        var count = await db.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM universe_thumbnail WHERE universe_id = :universeId",
            new { universeId });
        if (count >= MaxUniverseThumbnails)
            throw new RobloxException(400, 1, "This universe has too many thumbnails.");

        var validImage = await ValidateImage(thumbnailStream);
        if (validImage == null)
            throw new RobloxException(400, 0, "Invalid image format");

        if (thumbnailStream.CanSeek)
            thumbnailStream.Position = 0;

        string contentKey;
        await using (var resized = await RenderingHandler.ResizeImage<MemoryStream, Stream>(
                         thumbnailStream, GameThumbnailWidth, GameThumbnailHeight))
        {
            contentKey = await SaveThumbnailPngToDisk(resized);
        }

        var sortOrder = await db.QuerySingleAsync<int>(
            "SELECT COALESCE(MAX(sort_order), -1) + 1 FROM universe_thumbnail WHERE universe_id = :universeId",
            new { universeId });

        var id = await InsertAsync("universe_thumbnail", new
        {
            universe_id = universeId,
            content_url = contentKey,
            moderation_status = (int)ModerationStatus.AwaitingApproval,
            sort_order = sortOrder,
            is_auto_generated = false,
            created_at = DateTime.UtcNow,
            updated_at = DateTime.UtcNow,
        });

        Writer.Info(LogGroup.GameIconRender, "Added universe thumbnail {0} for universe {1}", id, universeId);
        return id;
    }

    public async Task DeleteUniverseThumbnail(long universeId, long thumbnailId)
    {
        var row = await db.QuerySingleOrDefaultAsync<UniverseThumbnailDbRow>(@"
                SELECT id, universe_id, content_url, moderation_status, sort_order, is_auto_generated, created_at, updated_at
                FROM universe_thumbnail
                WHERE id = :id AND universe_id = :universeId",
            new { id = thumbnailId, universeId });

        if (row == null)
            throw new RobloxException(400, 0, "Thumbnail not found");

        await db.ExecuteAsync("DELETE FROM universe_thumbnail WHERE id = :id", new { id = thumbnailId });
        await DeleteAssetContent(row.content_url, Storage.StorageArea.Thumbnail);
    }

    /// <summary>Primary approved thumbnail per universe (game tiles / multiget).</summary>
    public async Task<IEnumerable<ThumbnailEntry>> MultiGetUniverseGameThumbnails(IEnumerable<long> universeIds)
    {
        var ids = universeIds.Distinct().ToList();
        if (ids.Count == 0)
            return Array.Empty<ThumbnailEntry>();

        var rows = await db.QueryAsync<UniverseThumbnailDbRow>(@"
            SELECT DISTINCT ON (universe_id)
                id, universe_id, content_url, moderation_status, sort_order, is_auto_generated, created_at, updated_at
            FROM universe_thumbnail
            WHERE universe_id = ANY(:ids) AND moderation_status = :approved
            ORDER BY universe_id, sort_order ASC, id ASC",
            new { ids, approved = (int)ModerationStatus.ReviewApproved });

        var rowsMap = rows.ToDictionary(r => r.universe_id);
        return ids.Select(id =>
        {
            if (rowsMap.TryGetValue(id, out var r))
            {
                return new ThumbnailEntry
                {
                    targetId = r.universe_id,
                    imageUrl = BuildThumbnailCdnUrl(r.content_url),
                    state = ThumbnailState.Completed,
                    version = r.updated_at.Ticks.ToString(),
                };
            }

            return new ThumbnailEntry
            {
                targetId = id,
                imageUrl = "/img/placeholder/thumbnail.png",
                state = ThumbnailState.Completed,
                version = " "
            };
        }).ToList();
    }

    /// <summary>All approved thumbnails for carousel / media.</summary>
    public async Task<IReadOnlyList<UniverseThumbnailDevelopEntry>> ListApprovedUniverseThumbnails(long universeId)
    {
        var rows = await db.QueryAsync<UniverseThumbnailDbRow>(@"
                SELECT id, universe_id, content_url, moderation_status, sort_order, is_auto_generated, created_at, updated_at
                FROM universe_thumbnail
                WHERE universe_id = :universeId AND moderation_status = :approved
                ORDER BY sort_order ASC, id ASC",
            new { universeId, approved = (int)ModerationStatus.ReviewApproved });

        return rows.Select(MapDevelopEntry).ToList();
    }

    internal async Task InsertUniverseThumbnailFromRender(long universeId, string renderBase64, bool isAutoGenerated,
        ModerationStatus moderationStatus)
    {
        await EnsureUniverseExists(universeId);

        var count = await db.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM universe_thumbnail WHERE universe_id = :universeId",
            new { universeId });
        if (count >= MaxUniverseThumbnails)
            return;

        string contentKey;
        await using (var imageStream = await RenderingHandler.ResizeImage<MemoryStream, string>(
                           renderBase64, GameThumbnailWidth, GameThumbnailHeight))
        {
            contentKey = await SaveThumbnailPngToDisk(imageStream);
        }

        var sortOrder = await db.QuerySingleAsync<int>(
            "SELECT COALESCE(MAX(sort_order), -1) + 1 FROM universe_thumbnail WHERE universe_id = :universeId",
            new { universeId });

        await InsertAsync("universe_thumbnail", new
        {
            universe_id = universeId,
            content_url = contentKey,
            moderation_status = (int)moderationStatus,
            sort_order = sortOrder,
            is_auto_generated = isAutoGenerated,
            created_at = DateTime.UtcNow,
            updated_at = DateTime.UtcNow,
        });
    }

    public async Task ModerateUniverseThumbnail(long thumbnailId, bool isApproved)
    {
        var row = await db.QuerySingleOrDefaultAsync<UniverseThumbnailDbRow>(@"
                SELECT id, universe_id, content_url, moderation_status, sort_order, is_auto_generated, created_at, updated_at
                FROM universe_thumbnail WHERE id = :id",
            new { id = thumbnailId });

        if (row == null)
            throw new RobloxException(400, 0, "Thumbnail not found");

        if (row.moderation_status != ModerationStatus.AwaitingApproval)
            throw new RobloxException(400, 0, "Thumbnail is not pending moderation");

        if (isApproved)
        {
            await db.ExecuteAsync(
                "UPDATE universe_thumbnail SET moderation_status = :status, updated_at = NOW() WHERE id = :id",
                new { id = thumbnailId, status = (int)ModerationStatus.ReviewApproved });
        }
        else
        {
            await db.ExecuteAsync("DELETE FROM universe_thumbnail WHERE id = :id", new { id = thumbnailId });
            await DeleteAssetContent(row.content_url, Storage.StorageArea.Thumbnail);
        }
    }

    private async Task EnsureUniverseExists(long universeId)
    {
        var exists = await db.QuerySingleOrDefaultAsync<long?>(
            "SELECT id FROM universe WHERE id = :id LIMIT 1", new { id = universeId });
        if (exists == null)
            throw new RobloxException(400, 0, "Invalid universe ID");
    }

    private async Task<string> SaveThumbnailPngToDisk(Stream image)
    {
        if (image.CanSeek)
            image.Position = 0;

        string plainHash;
        using (var sha256 = SHA256.Create())
        {
            var bin = await sha256.ComputeHashAsync(image);
            plainHash = Convert.ToHexString(bin).ToLowerInvariant();
        }

        if (image.CanSeek)
            image.Position = 0;

        await Storage.FileStorage.PutIfAbsentAsync(Storage.StorageArea.Thumbnail, plainHash + ".png", image);
        return plainHash;
    }

    private static string BuildThumbnailCdnUrl(string contentKey) =>
        Storage.CdnUrls.Thumbnail(contentKey + ".png");

    private static UniverseThumbnailDevelopEntry MapDevelopEntry(UniverseThumbnailDbRow r) => new()
    {
        id = r.id,
        universeId = r.universe_id,
        contentUrl = BuildThumbnailCdnUrl(r.content_url),
        moderationStatus = r.moderation_status,
        sortOrder = r.sort_order,
        isAutoGenerated = r.is_auto_generated,
        created = r.created_at,
        updated = r.updated_at,
    };

    [Obsolete("Use ListUniverseThumbnails / AddUniverseThumbnail (universe_thumbnail table).")]
    public Task<long> CreateUniverseThumbnail(long universeId, Stream thumbnailStream) =>
        AddUniverseThumbnail(universeId, thumbnailStream);

    [Obsolete("Use ListUniverseThumbnails.")]
    public async Task<UniverseThumbnailEntry?> GetUniverseThumbnail(long universeId)
    {
        var list = await ListApprovedUniverseThumbnails(universeId);
        if (list.Count == 0) return null;
        var first = list[0];
        return new UniverseThumbnailEntry
        {
            id = first.id,
            universeId = first.universeId,
            contentUrl = first.contentUrl ?? "",
            sortOrder = first.sortOrder,
        };
    }

    public class UniverseThumbnailEntry
    {
        public long id { get; set; }
        public long universeId { get; set; }
        public string contentUrl { get; set; } = "";
        public int sortOrder { get; set; }
    }
}
