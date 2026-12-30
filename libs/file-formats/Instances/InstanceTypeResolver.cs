using System.Collections.Concurrent;

namespace Aisaka.FileFormats.Instances
{
    internal static class InstanceTypeResolver
    {
        private static readonly ConcurrentDictionary<string, Type?> _cache = new();

        public static Type? Resolve(string fullTypeName) =>
            _cache.GetOrAdd(fullTypeName, static name => Type.GetType(name));
    }
}
