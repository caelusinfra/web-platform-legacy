using NetCord;
using NetCord.Rest;
using Aisaka.Dto.Users;
using Aisaka.Models.Staff;
using Aisaka.Models.Users;
using Aisaka.WebCore.Attributes;

namespace Aisaka.Web.Discord.Commands.User;

internal static class UserCommand
{
    internal static SlashCommandProperties BuildProperties() =>
        new SlashCommandProperties("user", "View a user's profile.")
            .WithOptions(new[]
            {
                new ApplicationCommandOptionProperties(ApplicationCommandOptionType.String, "username",
                    "Username to look up. Leave empty for your own profile, if linked.")
                    .WithRequired(false),
            })
            .WithContexts(new[]
            {
                InteractionContextType.Guild,
                InteractionContextType.BotDMChannel,
                InteractionContextType.DMChannel,
            })
            .WithIntegrationTypes(new[]
            {
                ApplicationIntegrationType.GuildInstall,
                ApplicationIntegrationType.UserInstall,
            });

    internal static async Task HandleCommand(SlashCommandInteraction cmd)
    {
        await cmd.SendResponseAsync(InteractionCallback.DeferredMessage());

        try
        {
            var users = Services.ServiceProvider.GetOrCreate<Services.UsersService>();

            string? username = cmd.Data.Options?.FirstOrDefault(o => o.Name == "username")?.Value;

            Task RespondMissing() => cmd.ModifyResponseAsync(msg => msg.Content = username != null
                ? $"**{username}** doesn't seem to exist.. How strange."
                : "That user doesn't seem to exist.. How strange.");

            long userId;
            if (username != null)
            {
                try
                {
                    userId = await users.GetUserIdFromUsername(username);
                }
                catch
                {
                    await RespondMissing();
                    return;
                }
            }
            else
            {
                try
                {
                    userId = await users.GetUserIdByDiscordId((long)cmd.User.Id);
                }
                catch
                {
                    await cmd.ModifyResponseAsync(msg => msg.Content = "No username specified and no linked account.");
                    return;
                }
            }

            var userInfo = await users.GetUserById(userId);
            if (userInfo == null)
            {
                await RespondMissing();
                return;
            }

            var membership = await users.GetUserMembership(userId);
            var presence = (await users.MultiGetPresence(new[] { userId })).FirstOrDefault();

            var permissions = await users.GetStaffPermissions(userId);
            var isAdministrator = StaffFilterAttribute.IsOwner(userId) ||
                                  permissions.Any(p => p.permission == Access.SetPermissions);

            using var friends = Services.ServiceProvider.GetOrCreate<Services.FriendsService>();
            var friendCount = await friends.CountFriends(userId);
            var followerCount = await friends.CountFollowers(userId);
            var followingCount = await friends.CountFollowings(userId);

            using var accountInfo = Services.ServiceProvider.GetOrCreate<Services.AccountInformationService>();
            var inventoryPrivacy = await accountInfo.GetUserInventoryPrivacy(userId);

            using var inventory = Services.ServiceProvider.GetOrCreate<Services.InventoryService>();
            var rap = await inventory.GetUserRap(userId);

            using var thumbnails = Services.ServiceProvider.GetOrCreate<Services.ThumbnailsService>();
            var avatarUrl = (await thumbnails.GetUserThumbnails(new[] { userId })).FirstOrDefault()?.imageUrl;

            var currentType = membership?.membershipType ?? MembershipType.None;
            var embed = BuildEmbed(userInfo, currentType, isAdministrator, friendCount, followerCount, followingCount, inventoryPrivacy, rap, presence, avatarUrl);

            await cmd.ModifyResponseAsync(msg => msg.Embeds = new[] { embed });
        }
        catch (Exception ex)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord Bot: /user error: {ex.Message}");
            await cmd.ModifyResponseAsync(msg => msg.Content = "An error occurred. Try again later.");
        }
    }

    private static EmbedProperties BuildEmbed(
        UserInfo userInfo,
        MembershipType membership,
        bool isAdministrator,
        int friends,
        int followers,
        int following,
        InventoryPrivacy inventoryPrivacy,
        long rap,
        PresenceEntry? presence,
        string? avatarUrl)
    {
        var emojiStr = string.Join(" ", new[]
        {
            isAdministrator ? Emojis.AisakaEmoji() : "",
            Emojis.GetMembershipEmojiString(membership),
        }.Where(s => !string.IsNullOrEmpty(s)));

        var displayName = string.IsNullOrEmpty(userInfo.displayName) ? userInfo.username : userInfo.displayName;
        var title = $"{displayName} (@{userInfo.username}){(string.IsNullOrEmpty(emojiStr) ? "" : $" {emojiStr}")}";

        string lastOnline;
        if (presence != null)
        {
            var age = DateTime.UtcNow - presence.lastOnline;
            lastOnline = age.TotalMinutes < 5
                ? "Now"
                : $"<t:{((DateTimeOffset)presence.lastOnline).ToUnixTimeSeconds()}:R>";
        }
        else
        {
            lastOnline = "N/A";
        }

        var created = ((DateTimeOffset)DateTime.SpecifyKind(userInfo.created, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var socialStats = $"-# **{friends:N0} Friends | {followers:N0} Followers | {following:N0} Following**";

        var fields = new List<EmbedFieldProperties>
        {
            new() { Name = "ID", Value = userInfo.userId.ToString(), Inline = true },
            new() { Name = "Terminated", Value = userInfo.IsDeleted() ? "True" : "False", Inline = true },
            new() { Name = "Inventory", Value = FormatInventoryPrivacy(inventoryPrivacy), Inline = true },
            new() { Name = "RAP", Value = rap.ToString("N0"), Inline = true },
            new() { Name = "Created", Value = $"<t:{created}:D>", Inline = true },
            new() { Name = "Last Online", Value = lastOnline, Inline = true },
        };

        if (!string.IsNullOrWhiteSpace(userInfo.description))
        {
            var desc = userInfo.description.Length > 1024
                ? userInfo.description[..1021] + "..."
                : userInfo.description;
            fields.Add(new EmbedFieldProperties { Name = "Description", Value = desc, Inline = false });
        }

        var embed = new EmbedProperties()
            .WithTitle(title)
            .WithUrl($"https://www.{Aisaka.Configuration.ReallyBasedUrl}/users/{userInfo.userId}/profile")
            .WithDescription(socialStats)
            .WithColor(new Color(0xFF5E5E))
            .WithFields(fields);

        if (!string.IsNullOrEmpty(avatarUrl))
            embed = embed.WithThumbnail(new EmbedThumbnailProperties(avatarUrl));

        return embed;
    }

    private static string FormatInventoryPrivacy(InventoryPrivacy privacy) => privacy switch
    {
        InventoryPrivacy.NoOne => "Private",
        InventoryPrivacy.Friends => "Friends",
        InventoryPrivacy.FriendsAndFollowing => "Friends & Following",
        InventoryPrivacy.FriendsFollowingAndFollowers => "Friends & Followers",
        InventoryPrivacy.AllAuthenticatedUsers => "Public",
        InventoryPrivacy.AllUsers => "Public",
        _ => privacy.ToString(),
    };
}
