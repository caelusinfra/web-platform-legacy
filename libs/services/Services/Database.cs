using Dapper;
using Npgsql;

namespace Aisaka.Services;

public static class Database
{
    // PLEASE FORGIVE ME
    public static string dbConnectionString { get; set; } = string.Empty;

    // Lightweight in-process lock (replaces a kernel Mutex). Only used to serialize the
    // brief connection open + BeginTransaction setup in ServiceBase.InTransaction; see the
    // "already executing query" note there. SemaphoreSlim has no thread affinity, so it is
    // safe across the synchronous setup section.
    private static SemaphoreSlim connectionLock { get; } = new(1, 1);

    public static async Task AcquireConnectionLockAsync(string debugReason)
    {
        await connectionLock.WaitAsync();
    }

    public static void ReleaseConnectionLock()
    {
        connectionLock.Release();
    }

    // Each access returns a fresh NpgsqlConnection; Npgsql pools the underlying connections,
    // so callers (and Dapper) can open/use/dispose concurrently without sharing state.
    public static NpgsqlConnection connection => unsafeConnection;

    public static NpgsqlConnection unsafeConnection => new NpgsqlConnection(dbConnectionString);

    /// <summary>
    /// List of table names, use for preparing statements
    /// </summary>
    public static List<string> tableNames { get; set; } = new();

    /// <summary>
    /// A dictionary of tableName to tableColumns
    /// </summary>
    public static Dictionary<string, List<string>> tableToColumnMap { get; set; } = new();
    public static void Configure(string databaseConnectionString)
    {
        dbConnectionString = databaseConnectionString;

        using var conn = new NpgsqlConnection(dbConnectionString);
        conn.Open();
        
        var allTables = conn.Query("select * from information_schema.tables WHERE table_schema = :table_schema AND table_catalog = :table_catalog", new
        {
            table_schema = "public",
            table_catalog = conn.Database,
        });
        
        foreach (var item in allTables)
        {
            var cols = conn.Query("SELECT * FROM information_schema.columns WHERE table_schema = :schema AND table_name = :table AND table_catalog = :catalog", new
            {
                catalog = conn.Database,
                table = item.table_name,
                schema = "public",
            });
            tableNames.Add(item.table_name);
            tableToColumnMap.Add(item.table_name, new List<string>());
            foreach (var col in cols)
            {
                tableToColumnMap[item.table_name].Add(col.column_name);
            }
        }
        
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
}