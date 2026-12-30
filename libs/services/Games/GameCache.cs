using Aisaka.Dto.Games;
using Aisaka.Services;

namespace Aisaka.Services;
public class GetGamesListCache : GenericMemoryCache<string, IEnumerable<GameListEntry>>
{
    public GetGamesListCache() : base(TimeSpan.FromMinutes(1))
    {

    }
}