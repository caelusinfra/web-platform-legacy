using Aisaka.Logging;
using Aisaka.Services;

namespace Aisaka.Web.BackgroundServices;

public class GameServerCleanupService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var gameServer = new GameInstancesService();
                await gameServer.DeleteOldGameServers();
            }
            catch (Exception e)
            {
                Writer.Info(LogGroup.GameServerJoin, "KillOldServers task failed: {0}\n{1}", e.Message, e.StackTrace);
            }
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
