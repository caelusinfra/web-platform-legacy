using System.Collections.Concurrent;
using StackExchange.Redis;

namespace Aisaka.Cache;

public class DistributedCache
{
    private static ConnectionMultiplexer? _redis;
    public static StackExchange.Redis.ConnectionMultiplexer redis
    {
        get
        {
            if (_redis == null)
                throw new Exception("Redis is not available");
            return _redis;
        }
        set => _redis = value;
    }

    private static readonly ConcurrentDictionary<string, Tuple<string, DateTime>> cache = new();

    public static bool IsExpired(Tuple<string, DateTime> value)
    {
        return DateTime.UtcNow > value.Item2;
    }

    public static void Configure(string connectUrl)
    {
        redis = ConnectionMultiplexer.Connect(connectUrl);
        Task.Run(async () =>
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromMinutes(1));
                var toRemove = new List<string>();
                foreach (var k in cache)
                {
                    if (IsExpired(k.Value))
                    {
                        toRemove.Add(k.Key);
                    }
                }
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Cache, "[info] Aisaka.Cache.DistributedCache: Removing {0} expired items", toRemove.Count);
                foreach (var old in toRemove)
                {
                    cache.TryRemove(old, out _);
                }
            }
        });
    }

    private static void AddToCache(string key, string value, DateTime lifetime)
    {
        if (cache.Count > 10000)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.Cache, "[info] Aisaka.Cache.DistributedCache.cache is too large, key will not be added: {0}",key);
            return;
        }
        cache[key] = new (value, lifetime);
    }

    public async Task StringSetAsync(string key, string value)
    {
        await redis.GetDatabase(0).StringSetAsync(key, value);

        // TODO: lower ttl if we ever use multiple servers
        AddToCache(key, value, DateTime.UtcNow.Add(TimeSpan.FromHours(1)));
    }

    public async Task StringSetAsync(string key, string value, TimeSpan ttl)
    {
        await redis.GetDatabase(0).StringSetAsync(key, value, ttl);

        AddToCache(key, value, DateTime.UtcNow.Add(ttl));
    }

    public async Task StringSetAsync(string key, long value)
    {
        await StringSetAsync(key, value.ToString());
    }

    /// <summary>
    /// Equivalent of StringGetAsync except it only checks in-memory cache - doesn't make any calls to redis
    /// </summary>
    /// <param name="key">The key to lookup in the local dictionary</param>
    /// <returns>The value if it exists, or null</returns>
    public string? StringGetMemory(string key)
    {
        if (cache.TryGetValue(key, out var exists) && !IsExpired(exists))
            return exists.Item1;

        return null;
    }

    public async Task<string?> StringGetAsync(string key)
    {
        if (cache.TryGetValue(key, out var exists) && !IsExpired(exists))
            return exists.Item1;

        var value = await redis.GetDatabase(0).StringGetAsync(key);
        if (value.HasValue)
        {
            var keyLifetime = await redis.GetDatabase(0).KeyTimeToLiveAsync(key);
            var localCacheTtl = keyLifetime ?? TimeSpan.FromHours(1);
        
            AddToCache(key, value!, DateTime.UtcNow.Add(localCacheTtl));
        }

        return value;
    }

    public string? StringGet(string key)
    {
        return redis.GetDatabase(0).StringGet(key);
    }

    public void StringSet(string key, string value)
    {
        redis.GetDatabase(0).StringSet(key, value);
    }

    public async Task PushToQueue(RedisKey queueName, string value)
    {
        await redis.GetDatabase(0).ListRightPushAsync(queueName, value);
    }

    public async Task<RedisValue> PopFromQueue(RedisKey queueName)
    {
        return await redis.GetDatabase(0).ListLeftPopAsync(queueName);
    }

    public async Task KeyDeleteAsync(string key)
    {
        cache.TryRemove(key, out _);
        await redis.GetDatabase(0).KeyDeleteAsync(key);
    }

    public async Task PublishAsync(string channel, string message)
    {
        await redis.GetDatabase(0).PublishAsync(channel, message);
    }
}
