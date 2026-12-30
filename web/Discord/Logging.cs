using NetCord.Rest;
using Aisaka.Logging;

namespace Aisaka.Web.Discord;

//this is aids ai impl and not how i wanna do this but itll work temporarily

public static class Logs
{
    private static RestClient? _rest;

    public static void Initialize(RestClient rest)
    {
        _rest = rest;
    }

    public static async Task SendAsync(ulong channelId, EmbedProperties embed)
    {
        if (_rest == null || channelId == 0)
        {
            Writer.Info(LogGroup.Discord, "Logging: bot not ready or channelId not configured, dropping message");
            return;
        }

        try
        {
            await _rest.SendMessageAsync(channelId, new MessageProperties().WithEmbeds(new[] { embed }));
        }
        catch (Exception ex)
        {
            Writer.Info(LogGroup.Discord, "Logging.SendAsync failed for channel {0}: {1}", channelId, ex.Message);
        }
    }

}
