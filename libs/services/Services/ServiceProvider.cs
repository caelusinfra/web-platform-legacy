using System.Collections.Concurrent;

namespace Aisaka.Services;

public static class ServiceProvider
{
    private static readonly ConcurrentDictionary<string, IService> cachedServices = new();

    public static T GetOrCreate<T>(ServiceBase? parent = null) where T : ServiceBase, IDisposable, IService, new()
    {
        if (parent != null)
        {
            var child = new T();
            child.transactionConnection = parent.transactionConnection;
            return child;
        }

        var serviceName = typeof(T).FullName ?? typeof(T).Name;
        if (cachedServices.TryGetValue(serviceName, out var cached))
            return (T)cached;

        var service = new T();
        if (service.IsReusable() && service.IsThreadSafe())
            return (T)cachedServices.GetOrAdd(serviceName, service);

        return service;
    }
}
