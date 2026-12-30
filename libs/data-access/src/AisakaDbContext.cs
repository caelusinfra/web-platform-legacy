using System;
using System.Collections.Generic;
using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aisaka.DataAccess;

public partial class AisakaDbContext : DbContext
{
    public AisakaDbContext(DbContextOptions<AisakaDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AbuseReport> AbuseReports { get; set; }

    public virtual DbSet<Asset> Assets { get; set; }

    public virtual DbSet<AssetAdvertisement> AssetAdvertisements { get; set; }

    public virtual DbSet<AssetBadge> AssetBadges { get; set; }

    public virtual DbSet<AssetComment> AssetComments { get; set; }

    public virtual DbSet<AssetDatastore> AssetDatastores { get; set; }

    public virtual DbSet<AssetFavorite> AssetFavorites { get; set; }

    public virtual DbSet<AssetGamepass> AssetGamepasses { get; set; }

    public virtual DbSet<AssetIcon> AssetIcons { get; set; }

    public virtual DbSet<AssetMedium> AssetMedia { get; set; }

    public virtual DbSet<AssetPackage> AssetPackages { get; set; }

    public virtual DbSet<AssetPermission> AssetPermissions { get; set; }

    public virtual DbSet<AssetPlace> AssetPlaces { get; set; }

    public virtual DbSet<AssetPlayHistory> AssetPlayHistories { get; set; }

    public virtual DbSet<AssetServer> AssetServers { get; set; }

    public virtual DbSet<AssetServerPlayer> AssetServerPlayers { get; set; }

    public virtual DbSet<AssetThumbnail> AssetThumbnails { get; set; }

    public virtual DbSet<AssetVersion> AssetVersions { get; set; }

    public virtual DbSet<AssetVersionMetadataImage> AssetVersionMetadataImages { get; set; }

    public virtual DbSet<AssetVote> AssetVotes { get; set; }

    public virtual DbSet<CollectibleSaleLog> CollectibleSaleLogs { get; set; }

    public virtual DbSet<FeatureFlag> FeatureFlags { get; set; }

    public virtual DbSet<Group> Groups { get; set; }

    public virtual DbSet<GroupAuditLog> GroupAuditLogs { get; set; }

    public virtual DbSet<GroupEconomy> GroupEconomies { get; set; }

    public virtual DbSet<GroupRole> GroupRoles { get; set; }

    public virtual DbSet<GroupRolePermission> GroupRolePermissions { get; set; }

    public virtual DbSet<GroupSetting> GroupSettings { get; set; }

    public virtual DbSet<GroupSocialLink> GroupSocialLinks { get; set; }

    public virtual DbSet<GroupStatus> GroupStatuses { get; set; }

    public virtual DbSet<GroupUser> GroupUsers { get; set; }

    public virtual DbSet<GroupWall> GroupWalls { get; set; }

    public virtual DbSet<ModerationAdminMessage> ModerationAdminMessages { get; set; }

    public virtual DbSet<ModerationBadUsername> ModerationBadUsernames { get; set; }

    public virtual DbSet<ModerationBadUsernameLog> ModerationBadUsernameLogs { get; set; }

    public virtual DbSet<ModerationBan> ModerationBans { get; set; }

    public virtual DbSet<ModerationGiveItem> ModerationGiveItems { get; set; }

    public virtual DbSet<ModerationGiveRobux> ModerationGiveRobuxes { get; set; }

    public virtual DbSet<ModerationManageAsset> ModerationManageAssets { get; set; }

    public virtual DbSet<ModerationMigrateAsset> ModerationMigrateAssets { get; set; }

    public virtual DbSet<ModerationRefundTransaction> ModerationRefundTransactions { get; set; }

    public virtual DbSet<ModerationSetAlert> ModerationSetAlerts { get; set; }

    public virtual DbSet<ModerationUnban> ModerationUnbans { get; set; }

    public virtual DbSet<ModerationUpdateProduct> ModerationUpdateProducts { get; set; }

    public virtual DbSet<Universe> Universes { get; set; }

    public virtual DbSet<UniverseAsset> UniverseAssets { get; set; }

    public virtual DbSet<UniverseThumbnail> UniverseThumbnails { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserAsset> UserAssets { get; set; }

    public virtual DbSet<UserAvatar> UserAvatars { get; set; }

    public virtual DbSet<UserAvatarAsset> UserAvatarAssets { get; set; }

    public virtual DbSet<UserBadge> UserBadges { get; set; }

    public virtual DbSet<UserBan> UserBans { get; set; }

    public virtual DbSet<UserConversation> UserConversations { get; set; }

    public virtual DbSet<UserConversationMessage> UserConversationMessages { get; set; }

    public virtual DbSet<UserConversationMessageRead> UserConversationMessageReads { get; set; }

    public virtual DbSet<UserConversationParticipant> UserConversationParticipants { get; set; }

    public virtual DbSet<UserDiscord> UserDiscords { get; set; }

    public virtual DbSet<UserEconomy> UserEconomies { get; set; }

    public virtual DbSet<UserFollowing> UserFollowings { get; set; }

    public virtual DbSet<UserFriend> UserFriends { get; set; }

    public virtual DbSet<UserFriendRequest> UserFriendRequests { get; set; }

    public virtual DbSet<UserIdentifierHash> UserIdentifierHashes { get; set; }

    public virtual DbSet<UserInvite> UserInvites { get; set; }

    public virtual DbSet<UserMembership> UserMemberships { get; set; }

    public virtual DbSet<UserMessage> UserMessages { get; set; }

    public virtual DbSet<UserOutfit> UserOutfits { get; set; }

    public virtual DbSet<UserOutfitAsset> UserOutfitAssets { get; set; }

    public virtual DbSet<UserPasswordReset> UserPasswordResets { get; set; }

    public virtual DbSet<UserPermission> UserPermissions { get; set; }

    public virtual DbSet<UserPreviousUsername> UserPreviousUsernames { get; set; }

    public virtual DbSet<UserSetting> UserSettings { get; set; }

    public virtual DbSet<UserStatus> UserStatuses { get; set; }

    public virtual DbSet<WebSetting> WebSettings { get; set; }

    public virtual DbSet<UserTrade> UserTrades { get; set; }

    public virtual DbSet<UserTradeAsset> UserTradeAssets { get; set; }

    public virtual DbSet<UserTransaction> UserTransactions { get; set; }

    public virtual DbSet<PromoCode> PromoCodes { get; set; }

    public virtual DbSet<PromoCodeAward> PromoCodeAwards { get; set; }

    public virtual DbSet<PromoCodeRedemption> PromoCodeRedemptions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AisakaDbContext).Assembly);

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
