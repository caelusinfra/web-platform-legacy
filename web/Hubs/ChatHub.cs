using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Aisaka.Models.Sessions;
using Aisaka.Services;
using Aisaka.Services.Exceptions;
using Middleware = Aisaka.WebCore.Middleware;

namespace Aisaka.Web.Hubs;

public class ChatHub : Hub
{
    private readonly IHubContext<ChatHub> _hubContext;
    
    public ChatHub(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }
    private static ConcurrentDictionary<string, Aisaka.Dto.Chat.EventHandler> connectionIdToListener = new();

    private Aisaka.Models.Sessions.UserSession? userSession
    {
        get
        {
            var dict = Context.GetHttpContext()?.Items;
            if (dict?.ContainsKey(Aisaka.WebCore.Middleware.SessionMiddleware.CookieName) == true)
                return (UserSession?)dict[Middleware.SessionMiddleware.CookieName];

            return null;
        }
    }

    public async Task<string> ListenForMessages()
    {
        return Guid.NewGuid().ToString();
    }

    public override async Task OnConnectedAsync()
    {
        var ctx = Context.GetHttpContext();
        if (ctx == null)
            throw new RobloxException(400, 0, "BadRequest");
        if (userSession == null)
            throw new RobloxException(400, 0, "BadRequest");

        var id = Context.ConnectionId;
        var chat = Aisaka.Services.ServiceProvider.GetOrCreate<ChatService>();
        if (connectionIdToListener.ContainsKey(id))
            throw new Exception("EventHandler already set");

        connectionIdToListener[id] = await chat.ListenForMessages(userSession.userId, ev =>
        {
            Task.Run(async () =>
            {
                try
                {
                    var conn = _hubContext.Clients.Client(id);
                    await conn.SendAsync("ChatMessageReceived", JsonSerializer.Serialize(ev.message));
                }
                catch (Exception e)
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.RealTimeChat, "[error] error sending message for chat hub: {0}", e.Message);
                }
            });
        }, added =>
        {
            Task.Run(async () =>
            {
                try
                {
                    var conn = _hubContext.Clients.Client(id);
                    await conn.SendAsync("ChatConversationAdded", JsonSerializer.Serialize(added));
                }
                catch (Exception e)
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.RealTimeChat, "[error] error sending message for ChatConversationAdded hub: {0}", e.Message);
                }
            });
        }, t =>
        {
            Task.Run(async () =>
            {
                try
                {
                    var conn = _hubContext.Clients.Client(id);
                    await conn.SendAsync("ChatTyping", JsonSerializer.Serialize(t));
                }
                catch (Exception e)
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.RealTimeChat, "[error] error sending message for ChatTyping hub: {0}", e.Message);
                }
            });
        });
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (connectionIdToListener.TryRemove(Context.ConnectionId, out var listener))
        {
            try
            {
                listener.Disconnect();
            }
            catch (Exception e)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.RealTimeChat, "[error] error disconnecting chat listener: {0}", e.Message);
            }
        }

        return base.OnDisconnectedAsync(exception);
    }
}