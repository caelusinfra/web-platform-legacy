using NetCord;
using NetCord.Gateway;
using Aisaka.Models.Users;
using Aisaka.Services.Exceptions;
using Aisaka.Web.Discord.Commands.Membership;

namespace Aisaka.Web.Discord;

public class Bot : BackgroundService
{
    private GatewayClient _client = null!;
    private ulong _applicationId;
    private readonly System.Collections.Concurrent.ConcurrentQueue<(ulong discordUserId, IReadOnlyList<ulong> roleIds)> _queue = new();
    private bool _workerStarted = false;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _client = new GatewayClient(new BotToken(DiscordConfiguration.Token), new GatewayClientConfiguration
        {
            Intents = GatewayIntents.Guilds | GatewayIntents.GuildUsers,
        });

        _client.Ready += OnReady;
        _client.GuildCreate += OnGuildCreate;
        _client.GuildUserUpdate += OnGuildUserUpdate;
        _client.InteractionCreate += CommandRegistry.HandleInteraction;

        await _client.StartAsync();
        await Task.Delay(Timeout.Infinite, stoppingToken);
        await _client.CloseAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
    }

    private async ValueTask OnReady(ReadyEventArgs args)
    {
        _applicationId = args.ApplicationId;
        Logs.Initialize(_client.Rest);
        await CommandRegistry.RegisterGlobal(_client.Rest, _applicationId);
        StartQueueWorker();
    }

    private async ValueTask OnGuildCreate(GuildCreateEventArgs args)
    {
        if (_applicationId != 0)
            await CommandRegistry.RegisterGuild(_client.Rest, _applicationId, args.Guild.Id);

        await ReconcileGuild(args.Guild.Users.Values);
    }

    private async Task ReconcileGuild(IEnumerable<GuildUser> members)
    {
        try
        {
            var memberList = members.ToList();
            var users = Services.ServiceProvider.GetOrCreate<Services.UsersService>();

            var stored = (await users.GetMembershipsByDiscordIds(memberList.Select(u => (long)u.Id).ToList()))
                .ToDictionary(m => (ulong)m.discordId, m => m.membershipType);

            foreach (var member in memberList)
            {
                var current = stored.GetValueOrDefault(member.Id, MembershipType.None);
                if (Roles.GetReconciledMembership(member.RoleIds, current) != current)
                    _queue.Enqueue((member.Id, member.RoleIds));
            }
        }
        catch (Exception ex)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord Bot: error reconciling guild: {ex.Message}");
        }
    }

    private void StartQueueWorker()
    {
        // paranoia: Fuck you last, and fuck your queue. This just not working as it should
        /*
        if (_workerStarted) return;
        _workerStarted = true;

        _ = Task.Run(async () =>
        {
            while (true)
            {
                bool processed = false;
                while (_queue.TryDequeue(out var item))
                {
                    await ApplyReconcile(item.discordUserId, item.roleIds);
                    processed = true;
                }
                if (!processed)
                    await Task.Delay(100);
            }
        });
        */
    }

    private ValueTask OnGuildUserUpdate(GuildUser user)
    {
        _queue.Enqueue((user.Id, user.RoleIds));
        return default;
    }

    private static async Task ApplyReconcile(ulong discordUserId, IReadOnlyList<ulong> roleIds)
    {
        try
        {
            var users = Services.ServiceProvider.GetOrCreate<Services.UsersService>();
            long userId = await users.GetUserIdByDiscordId((long)discordUserId);

            var current = (await users.GetUserMembership(userId))?.membershipType ?? MembershipType.None;
            var reconciled = Roles.GetReconciledMembership(roleIds, current);
            if (reconciled != current)
                await users.InsertOrUpdateMembership(userId, reconciled);
        }
        catch (RecordNotFoundException)
        {
        }
        catch (Exception ex)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Discord, $"Discord Bot: error for user {discordUserId}: {ex.Message}");
        }
    }
}
