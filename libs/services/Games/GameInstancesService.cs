using Dapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Npgsql;
using Aisaka.Dto.Assets;
using Aisaka.Dto.Games;
using Aisaka.Grid.Client;
using Aisaka.Grid.Commands;
using Aisaka.Libraries.EasyJwt;
using Aisaka.Logging;
using Aisaka.Metrics;
using Aisaka.Models;
using Aisaka.Models.Assets;
using Aisaka.Models.Economy;
using Aisaka.Models.GameServer;
using Aisaka.Services.App.FeatureFlags;
using Aisaka.Services.Exceptions;
using System.Diagnostics;
using System.ServiceModel;
using static Dapper.SqlMapper;
using static Aisaka.Services.GameInstancesService;

// TODO(swag): REWRITE THIS
namespace Aisaka.Services;

public class GameInstancesService : ServiceBase
{
    //
    //private static string baseUrl { get; } = "http://100.96.212.36:64989";
    private static string baseUrl { get; } = "http://10.2.0.8:64989";
    private static RCCServiceSoapClient? soapClient { get; set; } = null;

    private const string ClientJoinTicketType = "GameJoinTicketV1.1";
    private static string jwtKey { get; set; } = string.Empty;
    private static EasyJwt jwt { get; } = new();

    public static void Configure(string newJwtKey)
    {
        jwtKey = newJwtKey;

        var binding = new BasicHttpBinding(BasicHttpSecurityMode.None)
        {
            MaxReceivedMessageSize = int.MaxValue,
            SendTimeout = TimeSpan.FromMinutes(1)
        };

        soapClient = new RCCServiceSoapClient(binding, new EndpointAddress(baseUrl));
    }

    /// <summary>
    /// Create a ticket for joining a game
    /// </summary>
    /// <param name="userId">The ID of the user</param>
    /// <param name="placeId">The ID of the place</param>
    /// <returns></returns>
    public string CreateTicket(long userId, long placeId)
    {
        var entry = new GameServerJwt
        {
            t = ClientJoinTicketType,
            userId = userId,
            placeId = placeId,
            iat = DateTimeOffset.Now.ToUnixTimeSeconds(),
        };
        return jwt.CreateJwt(entry, jwtKey);
    }

    public bool IsExpired(long issuedAt)
    {
        var createdAt = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc).AddSeconds(issuedAt);
        var notExpired = createdAt.Add(TimeSpan.FromMinutes(5)) > DateTime.UtcNow;
        if (!notExpired)
        {
            return true;
        }

        return false;
    }

    public GameServerJwt DecodeTicket(string ticket)
    {
        var value = jwt.DecodeJwt<GameServerJwt>(ticket, jwtKey);
        if (value.t != ClientJoinTicketType) throw new ArgumentException("Invalid ticket");
        if (IsExpired(value.iat))
        {
            throw new ArgumentException("Invalid ticket");
        }

        return value;
    }

    public async Task OnPlayerJoin(long userId, long placeId, string serverId)
    {
        // aexo: if the player is still tracked as being in another game, evict them from it
        var currentGames = await GetGamesUserIsPlaying(userId);
        foreach (var currentGame in currentGames.Where(g => g.assetId != placeId))
        {
            Writer.Info(LogGroup.GameServerJoin,
                "User {0} joined place {1} while still in game {2}, kicking them from it",
                userId, placeId, currentGame.assetId);
            await KickPlayerFromGameServer(userId, currentGame.assetId);
        }

        await db.ExecuteAsync(
            "INSERT INTO asset_server_player (asset_id, user_id, server_id) VALUES (:asset_id, :user_id, :server_id::uuid)",
            new
            {
                asset_id = placeId,
                user_id = userId,
                server_id = serverId,
            });
        await InsertAsync("asset_play_history", new
        {
            asset_id = placeId,
            user_id = userId,
        });

        await InTransaction(async _ =>
        {
            var visits = await db.QuerySingleAsync<long>(
                "UPDATE asset_place SET visit_count = visit_count + 1 WHERE asset_id = :id RETURNING visit_count",
                new { id = placeId });

            var awardVisit = (visits % 10) == 0;
            if (!awardVisit)
                return 0;

            using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);
            var placeDetails = await assets.GetAssetCatalogInfo(placeId);
            using var ec = ServiceProvider.GetOrCreate<EconomyService>(this);

            if (placeDetails.creatorType == CreatorType.Group)
            {
                await InsertAsync("user_transaction", new
                {
                    amount = 1L,
                    currency_type = CurrencyType.Robux,
                    user_id_one = (long?)null,
                    user_id_two = userId,
                    group_id_one = placeDetails.creatorTargetId,
                    type = PurchaseType.PlaceVisit,
                    // store id of the game as well
                    asset_id = placeId,
                });
            }
            else
            {
                await ec.IncrementCurrency(CreatorType.User, placeDetails.creatorTargetId, CurrencyType.Robux, 1);
                await InsertAsync("user_transaction", new
                {
                    amount = 1L,
                    currency_type = CurrencyType.Robux,
                    user_id_one = placeDetails.creatorTargetId,
                    user_id_two = userId,
                    type = PurchaseType.PlaceVisit,
                    // store id of the game as well
                    asset_id = placeId,
                });
            }

            return 0;
        });
    }

    public async Task OnPlayerLeave(long userId, long placeId, string serverId)
    {
        await db.ExecuteAsync(
            "DELETE FROM asset_server_player WHERE user_id = :user_id AND server_id = :server_id::uuid", new
            {
                server_id = serverId,
                user_id = userId,
            });
        var latestSession = await db.QuerySingleOrDefaultAsync<AssetPlayEntry>(
            "SELECT id, created_at as createdAt FROM asset_play_history WHERE user_id = :user_id AND asset_id = :asset_id AND ended_at IS NULL ORDER BY asset_play_history.id DESC LIMIT 1",
            new
            {
                user_id = userId,
                asset_id = placeId,
            });
        if (latestSession != null)
        {
            await db.ExecuteAsync("UPDATE asset_play_history SET ended_at = now() WHERE id = :id", new
            {
                id = latestSession.id,
            });

            if (latestSession.createdAt.Year != DateTime.UtcNow.Year) return;

            var playtimeMin = (long)Math.Truncate((DateTime.UtcNow - latestSession.createdAt).TotalMinutes);
            const long rbxMultiplier = 2;
            var earnedRobux = Math.Min(playtimeMin, 10) * rbxMultiplier;

            if (earnedRobux <= 0)
                return;

            const long maxEarningsPeriodRobux = 1000; // per 12 hours
            long earningsToday;
            using (var ec = ServiceProvider.GetOrCreate<EconomyService>(this))
            {
                earningsToday = await ec.CountTransactionEarningsOfType(userId, PurchaseType.PlayingGame, null, TimeSpan.FromHours(12));
            }

            if (earningsToday >= maxEarningsPeriodRobux)
                return;

            var remaining = Math.Max(0, maxEarningsPeriodRobux - earningsToday);
            var payout = Math.Min(earnedRobux, remaining);
            if (payout <= 0)
                return;

            await InTransaction(async _ =>
            {
                using var ec = ServiceProvider.GetOrCreate<EconomyService>(this);
                await ec.IncrementCurrency(CreatorType.User, userId, CurrencyType.Robux, payout);
                await InsertAsync("user_transaction", new
                {
                    amount = payout,
                    currency_type = CurrencyType.Robux,
                    user_id_one = userId,
                    user_id_two = 1,
                    type = PurchaseType.PlayingGame,
                    // store id of the game they played as well
                    asset_id = placeId,
                });

                return 0;
            });
        }
    }

    public async Task StartGame(long placeId, Guid gameServerId, int gameServerPort)
    {
        GamesService gamesService = ServiceProvider.GetOrCreate<GamesService>();
        AssetsService assetsService = ServiceProvider.GetOrCreate<AssetsService>();
        PlaceEntry placeData = (await gamesService.MultiGetPlaceDetails(new[] { placeId })).First();
        AssetVersionEntry latestVersion = await assetsService.GetLatestAssetVersion(placeId);

        try
        {
            Job job = new Job()
            {
                id = gameServerId.ToString(),
                expirationInSeconds = TimeSpan.FromDays(5).TotalSeconds, // right now, renewlease is not working, and i have no idea why, so just set a really long expiration time and rely on the shutdown logic to clean up old servers
            };

            ScriptExecution scriptExecution = new ScriptExecution()
            {
                name = "Gameserver",
                script = JsonConvert.SerializeObject(
                    new GameServerCommand(
                        new GameServerSettings
                        (
                            placeId,
                            placeData.universeId,
                            1,
                            "",
                            "None",
                            $"{Aisaka.Configuration.ReallyBasedUrl}",
                            gameServerId,
                            // "37.114.41.11",
                            "51.161.106.26",
                            1,
                            15,
                            placeData.maxPlayerCount,
                            1000,
                            "apiKey",
                            placeData.maxPlayerCount + 35,
                            "None",
                            0,
                            placeData.builderId,
                            placeData.builderType.ToString(),
                            Convert.ToInt32(latestVersion.versionNumber),
                            null,
                            $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={placeId}",
                            "",
                            gameServerPort
                        )
                    ),
                    Formatting.None,
                    new[]
                    {
                        new StringEnumConverter()
                    }
                )
            };

            soapClient.OpenJobEx(job, scriptExecution);
        }
        catch (Exception e)
        {
            Writer.Info(LogGroup.GameServerJoin, "Failed to open game server job: {0}", e.ToString());
        }
    }
    public async Task RobloxShutdownAllServers()
    {
        var servers = await db.QueryAsync<GameServerEntry>(
            "SELECT id::text, asset_id as assetId FROM asset_server");
        foreach (var server in servers)
        {
            try
            {
                await ShutDownServer(server.id, ServerActionReason.Roblox);
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.GameServerJoin, "Error shutting down server {0} for place {1}: {2}", server.id, server.assetId, e.Message);
            }
        }
    }

    public async Task ShutDownServer(string serverId, ServerActionReason reason = ServerActionReason.Developer)
    {
        var data = await db.QuerySingleOrDefaultAsync("SELECT server_connection, asset_id FROM asset_server WHERE id = :id::uuid",
            new { id = serverId });
        if (data == null) throw new RecordNotFoundException();

        await soapClient.ExecuteExAsync(serverId, new ScriptExecution()
        {
            name = "ServerAction",
            script = JsonConvert.SerializeObject(
                    new ServerActionCommand(new ServerActionSettings(ServerActionType.Shutdown, reason, "Shutdown by developer")),
                    Formatting.None,
                    new[]
                    {
                        new StringEnumConverter()
                    }
                )
        }
        );
        await soapClient.CloseJobAsync(serverId);
        await DeleteGameServer(serverId);
    }

    public async Task ShutDownAllServersForPlace(long placeId)
    {
        // Get all running servers for this place
        var servers = await db.QueryAsync<GameServerEntry>(
            "SELECT id::text, asset_id as assetId FROM asset_server WHERE asset_id = :id",
            new { id = placeId });

        // Shut down each server
        foreach (var server in servers)
        {
            try
            {
                await ShutDownServer(server.id);
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.GameServerJoin, "Error shutting down server {0} for place {1}: {2}", server.id, placeId, e.Message);
                // Continue shutting down other servers even if one fails
            }
        }
    }

    public async Task<DateTime> GetLastServerPing(string serverId)
    {
        var result = await db.QuerySingleOrDefaultAsync("SELECT updated_at FROM asset_server WHERE id = :id::uuid", new
        {
            id = serverId,
        });

        return (DateTime)result.updated_at;
    }

    public async Task SetServerPing(string serverId)
    {
        await soapClient.RenewLeaseAsync(serverId, 60);
        await db.ExecuteAsync("UPDATE asset_server SET updated_at = :u WHERE id = :id::uuid", new
        {
            u = DateTime.UtcNow,
            id = serverId,
        });
    }

    public async Task DeleteGameServer(string serverId)
    {
        // then we can delete it...
        await db.ExecuteAsync("DELETE FROM asset_server_player WHERE server_id = :id::uuid", new { id = serverId });
        await db.ExecuteAsync("DELETE FROM asset_server WHERE id = :id::uuid", new { id = serverId });
    }

    public async Task<bool> IsPortTaken(int port)
    {
        int result = await db.QueryFirstOrDefaultAsync<int>(
            "SELECT port FROM asset_server WHERE port = :gsport",
            new
            {
                gsport = port,
            });
        return result != 0;
    }

    private async Task<GameServerPort> GetPreferredPortForGameServerAsync()
    {
        Random random = new Random();
        for (int i = 0; i < 100; i++)
        {
            int port = random.Next(60000, 64989);
            if (!await IsPortTaken(port))
                return new GameServerPort(port);
        }

        throw new Exception("Cannot find a free port for game server");
    }

    public async Task<GameServerDb> GetGameServer(Guid jobId)
    {
        return await db.QueryFirstOrDefaultAsync<GameServerDb>(
            "SELECT id, asset_id as assetId, ip, port, updated_at as updatedAt FROM asset_server WHERE id = :id::uuid",
            new
            {
                id = jobId,
            });
    }

    public async Task SetServerStatus(Guid jobId)
    {
        const string sql = @"
        UPDATE asset_server
        SET status = 2
        WHERE id = @jobId
          AND status != 2;";

        await db.ExecuteAsync(sql, new { jobId });
    }

    public async Task<GameServerGetOrCreateResponse> GetServerInstanceForPlace(long placeId)
    {
        // i hate floatzel
        //FeatureFlags.FeatureCheck(FeatureFlag.GameJoinEnabled);

        var gs = ServiceProvider.GetOrCreate<GamesService>();
        long maxPlayerCount = await gs.GetMaxPlayerCount(placeId);

        var servers = await db.QueryAsync<GameServerDb>(
            @"SELECT id, ip, port, status, asset_id as assetId, updated_at as updatedAt
          FROM asset_server
          WHERE (status = 1 OR status = 2) AND asset_id = @placeId",
            new { placeId });

        if (servers.Any())
        {
            foreach (var server in servers)
            {
                var currentPlayerCount = await GetGameServerPlayers(server.id.ToString());
                if (currentPlayerCount.Count() >= maxPlayerCount)
                    continue;

                var joinUrl = server.id.ToString();
                Writer.Info(LogGroup.GameServerJoin, "Found a good place! placeId = {0} port = {1} jobId = {2}", placeId, server.port, joinUrl);
                return new()
                {
                    status = server.status == ServerStatus.Loading ? JoinStatus.Loading : JoinStatus.Joining,
                    job = joinUrl,
                };
            }
        }

        var guid = Guid.NewGuid();
        var gamePort = await GetPreferredPortForGameServerAsync();

        await db.ExecuteAsync(
            @"INSERT INTO asset_server (id, asset_id, status, ip, port, server_connection)
          VALUES (@id, @asset_id, @status, @ip, @port, @server_connection)",
            new
            {
                id = guid,
                asset_id = placeId,
                status = ServerStatus.Loading,
                //ip = "37.114.41.11",
                ip = "51.161.106.26",
                port = gamePort.port,
                //server_connection = "100.96.212.36:64989",
                server_connection = "10.2.0.8:64989",
            });

        try
        {
            var watch = Stopwatch.StartNew();
            await StartGame(placeId, guid, gamePort.port);
            watch.Stop();
        }
        catch (Exception e)
        {
            await db.ExecuteAsync("DELETE FROM asset_server WHERE id = @id", new { id = guid });
            Writer.Info(LogGroup.GameServerJoin, $"gameserver failed to start {e.Message}, {e.StackTrace}");
            return new()
            {
                status = JoinStatus.Error
            };
        }

        return new()
        {
            status = JoinStatus.Loading,
            job = guid.ToString(),
        };
    }

    public async Task DeleteOldGameServers()
    {
        var serversToDelete = (await db.QueryAsync<GameServerEntry>("SELECT id::text, asset_id as assetId FROM asset_server WHERE updated_at <= :t", new
        {
            t = DateTime.UtcNow.Subtract(TimeSpan.FromMinutes(2)),
        })).ToList();
        Writer.Info(LogGroup.GameServerJoin, "[info] there are {0} bad servers", serversToDelete.Count);
        foreach (var server in serversToDelete)
        {
            var players = await GetGameServerPlayers(server.id);
            foreach (var player in players)
            {
                await OnPlayerLeave(player.userId, server.assetId, server.id);
            }
            Writer.Info(LogGroup.GameServerJoin, "[info] deleting server {0}", server.id);
            // asset_server_player.server_id has an ON DELETE CASCADE FK to asset_server.id, so
            // matching player rows are cleaned up automatically - no need to delete them here.
            await db.ExecuteAsync("DELETE FROM asset_server WHERE id = :id::uuid", new
            {
                id = server.id,
            });
        }
    }

    public async Task<IEnumerable<GameServerPlayer>> GetGameServerPlayers(string serverId)
    {
        return await db.QueryAsync<GameServerPlayer>(
            "SELECT user_id as userId, u.username FROM asset_server_player INNER JOIN \"user\" u ON u.id = asset_server_player.user_id WHERE server_id = :id::uuid", new
            {
                id = serverId,
            });
    }

    private class GameServerPlayerWithServer : GameServerPlayer
    {
        public string serverId { get; set; } = string.Empty;
    }

    public async Task<IEnumerable<GameServerEntryWithPlayers>> GetGameServers(long placeId, int offset, int limit)
    {
        var result = (await db.QueryAsync<GameServerEntryWithPlayers>("SELECT id::text, asset_id as assetId FROM asset_server WHERE asset_id = :id LIMIT :limit OFFSET :offset", new
        {
            id = placeId,
            limit,
            offset,
        })).ToList();
        if (result.Count == 0)
            return result;

        // Batch-load players for all returned servers in a single query (avoids N+1).
        var serverIds = result.Select(r => Guid.Parse(r.id)).ToList();
        var playerRows = await db.QueryAsync<GameServerPlayerWithServer>(
            "SELECT server_id::text AS server_id, asset_server_player.user_id, u.username FROM asset_server_player INNER JOIN \"user\" u ON u.id = asset_server_player.user_id WHERE server_id = ANY(:ids)",
            new { ids = serverIds });
        var playersByServer = playerRows
            .GroupBy(p => p.serverId)
            .ToDictionary(g => g.Key, g => g.Cast<GameServerPlayer>().ToList());

        foreach (var server in result)
        {
            server.players = playersByServer.GetValueOrDefault(server.id) ?? new List<GameServerPlayer>();
        }

        return result;
    }

    public async Task<IEnumerable<GameServerEntry>> GetGamesUserIsPlaying(long userId)
    {
        return await db.QueryAsync<GameServerEntry>(
             "SELECT s.id::text, s.asset_id as assetId FROM asset_server_player p INNER JOIN asset_server s ON s.id = p.server_id WHERE p.user_id = :id",
             new
             {
                 id = userId,
             });
    }

    public async Task KickPlayerFromGameServer(long userId)
    {
        var gameServers = (List<GameServerEntry>)await GetGamesUserIsPlaying(userId);
        foreach (var gameId in gameServers.Select(g => g.assetId).Distinct())
        {
            await KickPlayerFromGameServer(userId, gameId);
        }
    }

    public async Task KickPlayerFromGameServer(long userId, long gameId)
    {
        try
        {
            var gameServers = ((List<GameServerEntry>)await GetGamesUserIsPlaying(userId))
                .Where(g => g.assetId == gameId)
                .ToList();
            if (gameServers.Count == 0)
                return;

            foreach (var gameServerEntry in gameServers)
            {
                await soapClient.ExecuteExAsync(gameServerEntry.id, new ScriptExecution()
                {
                    name = "EvictPlayer",
                    script = JsonConvert.SerializeObject(
                        new EvictPlayerCommand(new EvictPlayerSettings(userId)),
                        Formatting.None,
                        new[]
                        {
                            new StringEnumConverter()
                        }
                    )
                });
            }
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.GameServerJoin,
                "Failed to kick user {0} from game {1}: {2}",
                userId, gameId, ex);
        }
    }

    public enum ServerStatus
    {
        Loading = 1,
        Ready
    }
    public class GameServerDb
    {
        public Guid id { get; set; }
        public long assetId { get; set; }
        public string ip { get; set; }
        public long port { get; set; }
        public DateTime updatedAt { get; set; }
        public ServerStatus status;
        //public int type;
    }

}
