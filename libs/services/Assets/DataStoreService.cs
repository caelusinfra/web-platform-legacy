using Dapper;
using Aisaka.Dto.Assets;

namespace Aisaka.Services;

public enum KeyType
{
    Standard = 1,
    Sorted,
}

public class DataStoreService : ServiceBase, IService
{
    private KeyType ParseType(string? type)
    {
        if (type == "sorted")
            return KeyType.Sorted;
        
        if (string.IsNullOrWhiteSpace(type) || type == "standard")
            return KeyType.Standard;
        throw new ArgumentException("Invalid " + nameof(type));
    }

    private async Task<IEnumerable<DataStoreEntry>> GetAllEntries(long placeId, string key, string scope, string name)
    {
        return await db.QueryAsync<DataStoreEntry>(
            "SELECT id, value from asset_datastore WHERE asset_id = :place_id AND key = :key AND scope = :scope AND name = :name ORDER BY id DESC",
            new
            {
                place_id = placeId,
                key,
                scope,
                name,
            });
    }

    private async Task PurgeExpiredEntries(DataStoreEntry[] all)
    {
        if (all.Length >= 5)
        {
            var idsToDelete = all.Skip(5).Select(item => item.id).ToList();
            if (idsToDelete.Count > 0)
            {
                await db.ExecuteAsync(
                    "DELETE FROM asset_datastore WHERE id = ANY(:ids)",
                    new { ids = idsToDelete });
            }
        }
    }

    public async Task Set(long placeId, string key, string type, string scope, string target, int valueLength, string value)
    {
        if (valueLength != value.Length)
            throw new Exception("ValueLength != value.length");
        if (valueLength > 1024 * 1024 * 1)
            throw new Exception("Value length limit exceeded, max 1MB");
        
        // target is the data store target (e.g. would be "DS" in game:GetService("DataStoreService"):GetDataStore("DS")
        // key is the DS key
        // scope is either global or a custom scope - essentially a key prefix
        
        var t = ParseType(type);
        // Note: Sorted DataStores store the same way as standard, just queried differently
        
        var uni = placeId == 0 ? 0 : await ServiceProvider.GetOrCreate<GamesService>().GetUniverseId(placeId);

        var entries = (await GetAllEntries(placeId, key, scope, target)).ToArray();
        await PurgeExpiredEntries(entries);
        if (entries.Length > 0 && entries[0].value == value)
            return; // No need to set
        
        await db.ExecuteAsync(
            "INSERT INTO asset_datastore (asset_id, universe_id, scope, key, name, value) VALUES (:place_id, :universe_id, :scope, :key, :name, :value)",
            new
            {
                place_id = placeId,
                universe_id = uni,
                scope = scope,
                key = key,
                name = target,
                value = value,
            });
    }

    public async Task<string?> Get(long placeId, string type, string scope, string key, string target)
    {
        var t = ParseType(type);
        // Both standard and sorted use the same storage, just different query patterns
        // For Get, we return the latest value regardless of type
        
        var ent = await GetAllEntries(placeId, key, scope, target);
        return ent.FirstOrDefault()?.value;
    }
    
    public async Task<List<object>> GetSortedValues(long placeId, string type, string scope, string key, int pageSize, bool ascending, int minValue, int maxValue)
    {
        // For sorted DataStores, we need to return all entries with their targets (e.g., player IDs) and values (scores)
        // Query all entries for this key/scope combination, getting the latest value per target (name)
        var entries = await db.QueryAsync<dynamic>(
            "SELECT DISTINCT ON (name) id, name, value FROM asset_datastore WHERE asset_id = :place_id AND key = :key AND scope = :scope ORDER BY name, id DESC",
            new
            {
                place_id = placeId,
                key = key,
                scope = scope,
            });
        
        var result = new List<object>();
        
        foreach (var entry in entries)
        {
            // Try to parse value as integer for sorting
            if (int.TryParse(entry.value, out int numericValue))
            {
                // Apply min/max filters if specified
                if (maxValue > 0 && (numericValue < minValue || numericValue > maxValue))
                    continue;
                    
                result.Add(new
                {
                    Target = (string)entry.name, // This is the player ID or key
                    Value = numericValue,
                });
            }
        }
        
        // Sort by value
        result = ascending 
            ? result.OrderBy(e => ((dynamic)e).Value).Take(pageSize).ToList()
            : result.OrderByDescending(e => ((dynamic)e).Value).Take(pageSize).ToList();
        
        return result;
    }
    
    public bool IsThreadSafe()
    {
        return false;
    }

    public bool IsReusable()
    {
        return false;
    }
}