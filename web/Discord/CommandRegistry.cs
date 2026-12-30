using NetCord;
using NetCord.Rest;
using Aisaka.Logging;
using Aisaka.Web.Discord.Commands.Membership;
using Aisaka.Web.Discord.Commands.User;

namespace Aisaka.Web.Discord;

internal static class CommandRegistry
{
    internal static async Task RegisterGlobal(RestClient rest, ulong appId)
    {
        try
        {
            await rest.CreateGlobalApplicationCommandAsync(appId, UserCommand.BuildProperties());
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.Discord, "Discord Bot: RegisterGlobal failed: {0}\n{1}", ex.Message, ex.StackTrace);
        }
    }

    internal static async Task RegisterGuild(RestClient rest, ulong appId, ulong guildId)
    {
        try
        {
            await rest.BulkOverwriteGuildApplicationCommandsAsync(appId, guildId,
                [MembershipCommand.BuildProperties()]);
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.Discord, "Discord Bot: RegisterGuild failed for guild {0}: {1}\n{2}", guildId, ex.Message, ex.StackTrace);
        }
    }

    internal static ValueTask HandleInteraction(Interaction interaction)
    {
        _ = interaction switch
        {
            SlashCommandInteraction cmd when cmd.Data.Name == "membership"
                => RunLogged("membership", () => MembershipCommand.HandleCommand(cmd)),
            SlashCommandInteraction cmd when cmd.Data.Name == "user"
                => RunLogged("user", () => UserCommand.HandleCommand(cmd)),
            StringMenuInteraction menu when menu.Data.CustomId == MembershipCommand.SelectCustomId
                => RunLogged("membership_select", () => MembershipCommand.HandleSelect(menu)),
            _ => Task.CompletedTask,
        };
        return default;
    }

    private static Task RunLogged(string label, Func<Task> handler) => Task.Run(async () =>
    {
        try
        {
            await handler();
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.Discord, "Discord Bot: handler '{0}' threw: {1}\n{2}", label, ex.Message, ex.StackTrace);
        }
    });
}
