using Aisaka.Models.GameServer;

namespace Aisaka.Dto.Games;

public class GameServerGetOrCreateResponse
{
    public JoinStatus status { get; set; }
    public string? job { get; set; }
}

public class GameServerMultiRunEntry
{
    public string id { get; set; } = string.Empty;
    public long placeId { get; set; }
    public int playerCount { get; set; }
    public int port { get; set; }
    /// <summary>
    /// Is the game server at max capacity?
    /// </summary>
    public bool isFull { get; set; }
}

public class GameServerInfoResponse
{
    public IEnumerable<GameServerMultiRunEntry> data { get; set; } = ArraySegment<GameServerMultiRunEntry>.Empty;
}

public class GameServerEmptyResponse
{
    
}

public class GameServerPlayer
{
    public long userId { get; set; }
    public string username { get; set; } = string.Empty;
}

public class GameServerEntry
{
    public string id { get; set; } = string.Empty;
    public long assetId { get; set; }
}

public class GameServerWithUpdated : GameServerEntry
{
    public DateTime updatedAt { get; set; }
}

public class GameServerEntryWithPlayers : GameServerEntry
{
    public IEnumerable<GameServerPlayer> players { get; set; } = ArraySegment<GameServerPlayer>.Empty;
}

public class GameServerPort
{
    public int port { get; set; }
    public int id { get; set; } = 0;

    public GameServerPort(int port, int id = 0)
    {
        this.port = port;
        this.id = id;
    }

    public string ApplyIdToUrl(string originalBaseUrl)
    {
        return originalBaseUrl + ":" + port;
    }
}

public class GameServerJwt
{
    public string t { get; set; } = string.Empty;
    public long userId { get; set; }
    public long placeId { get; set; }
    public long iat { get; set; }
}

public class GameServerTicketJwt
{
    public string t { get; set; } = string.Empty;
    public long placeId { get; set; }
    public string domain { get; set; } = string.Empty;
    public long iat { get; set; }
}

public class AssetPlayEntry
{
    public long id { get; set; }
    public DateTime createdAt { get; set; }
}

public class JoinGameRequest
{
    public long placeId { get; set; }
}

public class JoinGameInstanceRequest
{
    public long placeId { get; set; }
    public Guid gameId { get; set; } = Guid.Empty;
}