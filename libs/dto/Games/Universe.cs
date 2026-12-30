using System.Collections.Generic;
using System.Text.Json.Serialization;
using Aisaka.Models.Assets;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Dto.Games;

public class UniverseCreator
{
    public long id { get; set; }
    public string name { get; set; }
    public CreatorType type { get; set; }
    public bool isRNVAccount { get; set; }
    public bool hasVerifiedBadge { get; set; }
}

public enum PrivacyType
{
    Public = 1,
    FriendsOnly,
    Private
}

public class GamesForCreatorDevelop
{
    public long id { get; set; }
    public string name { get; set; }
    public string? description { get; set; }
    public bool isArchived { get; set; } = false;
    public long rootPlaceId { get; set; }
    public bool isActive { get; set; }
    public PrivacyType privacyType { get; set; }
    public int creatorType { get; set; }
    public long creatorTargetId { get; set; }
    public string creatorName { get; set; }
    public DateTime created { get; set; }
    public DateTime updated { get; set; }
}

public enum UniverseAvatarType
{
    MorphToR6  = 1,
    MorphToR15  = 2,
    PlayerChoice = 3
}

public class MultiGetUniverseEntry
{
    [JsonPropertyOrder(1)]
    public long id { get; set; }
    [JsonPropertyOrder(2)]
    public long rootPlaceId { get; set; }
    [JsonPropertyOrder(3)]
    public string name { get; set; }
    [JsonPropertyOrder(4)]
    public string? description { get; set; }
    /// <summary>Roblox mobile expects this (original template place name).</summary>
    [JsonPropertyOrder(5)]
    public string sourceName => name ?? "";
    /// <summary>Roblox mobile expects this alongside universe description.</summary>
    [JsonPropertyOrder(6)]
    public string sourceDescription => description ?? "";
    [JsonPropertyOrder(7)]
    public UniverseCreator creator => new UniverseCreator()
    {
        id = creatorId,
        type = creatorType,
        name = creatorName ?? "",
        isRNVAccount = false,
        hasVerifiedBadge = false,
    };
    [JsonPropertyOrder(8)]
    public long? price { get; set; }
    [JsonPropertyOrder(9)]
    public IReadOnlyList<string> allowedGearGenres => new[] { "All" };
    [JsonPropertyOrder(10)]
    public IReadOnlyList<string> allowedGearCategories => System.Array.Empty<string>();
    [JsonPropertyOrder(11)]
    public bool isGenreEnforced => true;
    [JsonPropertyOrder(12)]
    public bool copyingAllowed => false;
    /// <summary>Concurrent players in root place (mobile game details / preview).</summary>
    [JsonPropertyOrder(13)]
    public long playing { get; set; }
    [JsonPropertyOrder(14)]
    public long visits { get; set; }
    [JsonPropertyOrder(15)]
    public int maxPlayers { get; set; }
    [JsonPropertyOrder(16)]
    public DateTime created { get; set; }
    [JsonPropertyOrder(17)]
    public DateTime updated { get; set; }
    [JsonPropertyOrder(18)]
    public bool studioAccessToApisAllowed { get; set; }
    [JsonPropertyOrder(19)]
    public bool createVipServersAllowed { get; set; }
    [JsonPropertyOrder(20)]
    public UniverseAvatarType universeAvatarType { get; set; }
    [JsonPropertyOrder(21)]
    public Genre genre { get; set; }
    [JsonPropertyOrder(22)]
    public bool isAllGenre => genre == Genre.All;
    [JsonPropertyOrder(23)]
    public bool isFavoritedByUser { get; set; }
    [JsonPropertyOrder(24)]
    public long favoritedCount { get; set; }

    [JsonIgnore]
    public long creatorId { get; set; }
    [JsonIgnore]
    public CreatorType creatorType { get; set; }
    [JsonIgnore]
    public string creatorName { get; set; }
}

public class GameListEntry
{
    public long universeId { get; set; }
    public string name { get; set; }
    public long placeId { get; set; }
    public string gameDescription { get; set; }
    public int playerCount { get; set; }
    public long visitCount { get; set; }
    public long creatorId { get; set; }
    public CreatorType creatorType { get; set; }
    public string creatorName { get; set; }
    public Genre genre { get; set; }
    public int totalUpVotes { get; set; }
    public int totalDownVotes { get; set; }
    public string? analyticsIdentifier { get; set; }
    public long? price { get; set; }
    public bool isShowSponsoredLabel { get; set; }
    public string nativeAdData { get; set; } = "";
    public bool isSponsored { get; set; }
    public string imageToken => "T_" + placeId + "_icon";
}

public class GamesForCreatorEntryDb
{
    public long id { get; set; }
    public string name { get; set; }
    public string? description { get; set; }
    public long rootAssetId { get; set; }
    public DateTime created { get; set; }
    public DateTime updated { get; set; }
    public long visitCount { get; set; }
}

public class RootPlaceEntry
{
    public long id { get; set; }
    public Type type => Type.Place;
}

public class GamesForCreatorEntry
{
    public long id { get; set; }
    public string name { get; set; }
    public string? description { get; set; }
    public RootPlaceEntry rootPlace { get; set; }
    public DateTime created { get; set; }
    public DateTime updated { get; set; }
    public long placeVisits { get; set; }
}

public class CreateUniverseResponse
{
    public long universeId { get; set; }
}

public class PlayEntry
{
    public DateTime createdAt { get; set; }
    public DateTime? endedAt { get; set; }
    public long placeId { get; set; }
}

public class SetMaxPlayerCountRequest
{
    public int maxPlayers { get; set; }
}
public class SetMorphTypeRequest
{
    public UniverseAvatarType morphType { get; set; }
}
public class SetRobloxPlaceIdRequest
{
    public long robloxPlaceId { get; set; }
}

public class UniverseGamePassEntryDb
{
    public long id { get; set; }
    public string name { get; set; }
    //public string displayName { get; set; }
    //public long productId { get; set;}
    public int priceRobux { get; set; }
    public bool isForSale { get; set; }
    public int sales { get; set; }
    public DateTime updated { get; set; }
    public DateTime created { get; set; }
}

public class UniverseGamePassEntry
{
    public long id { get; set; }
    public string name { get; set; }
    public string displayName { get; set; }
    public long productId { get; set; }
    public int price { get; set; }
    public bool isForSale { get; set; }
    public bool isOwned { get; set; }
    public int sales { get; set; }
    public DateTime updated { get; set; }
    public DateTime created { get; set; }
}

public class GamePassDetails
{
    public long assetId { get; set; }
    public long universeId { get; set; }
}

public class BadgeAwardDate
{
    public long badgeId { get; set; }
    public DateTime awardedDate { get; set; }
}

public class BadgeAssetDetailsDb
{
    public long id { get; set; }
    public string name { get; set; }
    public string description { get; set; }
    public bool enabled { get; set; }
    public long awardedCount { get; set; }
    public string? universeName { get; set; }
    public long? universeId { get; set; }
    public long? rootPlaceId { get; set; }
    public long pastDayAwardedCount { get; set; }
    public long pastDayUniverseVisitors { get; set; }
    public DateTime created { get; set; }
    public DateTime updated { get; set; }
    public ModerationStatus moderationStatus { get; set; }
    public BadgeStatistics statistics { get; set; }
    public BadgeAwardingUniverse awardingUniverse { get; set; }
}

public class BadgeAssetDetails
{
    public long id { get; set; }
    public string name { get; set; }
    public string description { get; set; }
    public string displayName { get; set; }
    public string displayDescription { get; set; }
    public bool enabled { get; set; }
    public long iconImageId { get; set; }
    public long displayIconImageId { get; set; }
    // not in official api but why not
    public ModerationStatus moderationStatus { get; set; }
    public DateTime created { get; set; }
    public DateTime updated { get; set; }
    public BadgeStatistics statistics { get; set; }
    public BadgeAwardingUniverse awardingUniverse { get; set; }
}

public class BadgeStatistics
{
    public long pastDayAwardedCount { get; set; }
    public long awardedCount { get; set; }
    public decimal winRatePercentage { get; set; }
}

public class BadgeAwardingUniverse
{
    public long id { get; set; }
    public string name { get; set; }
    public long rootPlaceId { get; set; }
}

public class BadgeDetails
{
    public long assetId { get; set; }
    public long universeId { get; set; }
    public bool enabled { get; set; }
}

public class BadgeUpdateRequest
{
    public string? name { get; set; }
    public string? description { get; set; }
    public bool enabled { get; set; }
}

public class DeveloperProductDb
{
    public long id { get; set; }
    public string name { get; set; }
    public string description { get; set; }
    public long iconImageAssetId { get; set; }
    public long price { get; set; }
    public long sales { get; set; }
    public bool isForSale { get; set; }
    public DateTime createdAt { get; set; }
    public DateTime updatedAt { get; set; }
    public long universeId { get; set; }
    public CreatorType creatorType { get; set; }
    public long creatorId { get; set; }
}

public class DeveloperProduct
{
    public long id { get; set; }
    public string name { get; set; }
    public string Description { get; set; }
    public long iconImageAssetId { get; set; }
    public long price { get; set; }
    public long sales { get; set; }
    public bool isForSale { get; set; }
    public DateTime createdAt { get; set; }
    public DateTime updatedAt { get; set; }
    public long universeId { get; set; }
    public CreatorType creatorType { get; set; }
    public long creatorId { get; set; }
}

public class DeveloperProducts
{
    public long id { get; set; }
    public string name { get; set; }
    public string description { get; set; }
    public long shopId { get; set; }
    public long iconImageAssetId { get; set; }
    public long? priceInRobux { get; set; }
    public long sales { get; set; }
}

public class UpdateDevProductRequest
{
    public string Name { get; set; }
    public string Description { get; set; }
    public long IconImageAssetId { get; set; }
    public long PriceInRobux { get; set; }
}

public class ProductReceipt
{
    public Guid id { get; set; }
    public long userId { get; set; }
    public long productId { get; set; }
    public long price { get; set; }
    public bool processed { get; set; }
    public DateTime createdAt { get; set; }
    public DateTime? processedAt { get; set; }
}

public class ReceiptResponse
{
    public long? playerId { get; set; }
    public long? placeId { get; set; }
    public bool isValid { get; set; }
    public long? productId { get; set; }
}

public class UniversePermission
{
    public long user_id { get; set; }
    public string permission { get; set; }
}