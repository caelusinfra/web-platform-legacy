using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;
using Aisaka.Cache;

namespace Aisaka.Services;

public static class Cache
{
    public static DistributedCache distributed { get; } = new();
    private static RedLockFactory? _redLock;
    public static RedLockFactory redLock
    {
        get
        {
            if (_redLock == null)
                throw new Exception("RedLock is not available");
            return _redLock;
        }
        set => _redLock = value;
    }

    public static void Configure(string connectUrl)
    {
        Aisaka.Cache.DistributedCache.Configure(connectUrl);
        redLock = RedLockFactory.Create(new List<RedLockMultiplexer>()
        {
            Aisaka.Cache.DistributedCache.redis,
        });
    }
}