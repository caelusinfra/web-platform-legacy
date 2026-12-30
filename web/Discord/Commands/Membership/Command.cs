using NetCord;
using NetCord.Rest;
using Aisaka.Dto.Users;
using Aisaka.Models.Users;

namespace Aisaka.Web.Discord.Commands.Membership;

internal static class MembershipCommand
{
    internal const string SelectCustomId = "membership_select";

    internal static SlashCommandProperties BuildProperties() =>
        new SlashCommandProperties("membership", "View and manage your membership.")
            .WithContexts(new[] { InteractionContextType.Guild })
            .WithIntegrationTypes(new[] { ApplicationIntegrationType.GuildInstall });

    internal static async Task HandleCommand(SlashCommandInteraction cmd)
    {
        await cmd.SendResponseAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        try
        {
            var guildUser = (GuildInteractionUser)cmd.User;
            var users = Services.ServiceProvider.GetOrCreate<Services.UsersService>();
            long userId = await users.GetUserIdByDiscordId((long)guildUser.Id);
            var userInfo = await users.GetUserById(userId);
            var membership = await users.GetUserMembership(userId);
            var currentType = membership?.membershipType ?? MembershipType.None;

            var available = Roles.GetAvailableMemberships(guildUser.RoleIds);

            await cmd.ModifyResponseAsync(msg =>
            {
                msg.Components = BuildComponents(userId, userInfo.username, currentType, available);
                msg.Flags = MessageFlags.IsComponentsV2;
            });
        }
        catch
        {
            await cmd.ModifyResponseAsync(msg =>
            {
                msg.Content = $"Your Discord account is not linked to an Aisaka account.";
            });
        }
    }

    internal static async Task HandleSelect(StringMenuInteraction menu)
    {
        if (!Enum.TryParse<MembershipType>(menu.Data.SelectedValues.First(), out var selectedType))
            return;

        if (menu.User is not GuildInteractionUser guildUser)
            return;

        if (selectedType != MembershipType.None && !Roles.GetAvailableMemberships(guildUser.RoleIds).Contains(selectedType))
        {
            await menu.SendResponseAsync(InteractionCallback.Message(
                new InteractionMessageProperties { Content = "You're not eligible for that membership.", Flags = MessageFlags.Ephemeral }));
            return;
        }

        await menu.SendResponseAsync(InteractionCallback.DeferredModifyMessage);

        try
        {
            var users = Services.ServiceProvider.GetOrCreate<Services.UsersService>();
            long userId = await users.GetUserIdByDiscordId((long)menu.User.Id);
            var userInfo = await users.GetUserById(userId);
            await users.InsertOrUpdateMembership(userId, selectedType);

            var available = Roles.GetAvailableMemberships(guildUser.RoleIds);

            await menu.ModifyResponseAsync(msg =>
            {
                msg.Components = BuildComponents(userId, userInfo.username, selectedType, available);
                msg.Flags = MessageFlags.IsComponentsV2;
            });
        }
        catch (Exception ex)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord Bot: error handling membership select for {menu.User.Id}: {ex.Message}");
        }
    }

    private static IEnumerable<IMessageComponentProperties> BuildComponents(long userId, string username, MembershipType current, List<MembershipType> available)
    {
        var header = $"### [{username}](https://www.{Aisaka.Configuration.ReallyBasedUrl}/users/{userId}/profile)";

        var container = new ComponentContainerProperties
        {
            new TextDisplayProperties(header),
            new ComponentSeparatorProperties()
        };

        var select = new StringMenuProperties(SelectCustomId);

        foreach (var type in available)
        {
            var meta = MembershipMetadata.GetMetadata(type);
            var option = new StringMenuSelectOptionProperties(meta.displayName, type.ToString())
                .WithDefault(type == current);
            var emoji = Roles.GetEmoji(type);
            if (emoji != null)
                option = option.WithEmoji(emoji);
            select.Add(option);
        }

        select.Add(new StringMenuSelectOptionProperties("None", MembershipType.None.ToString())
            .WithDefault(current == MembershipType.None));

        container.Add(select);

        return new[] { container };
    }
}
