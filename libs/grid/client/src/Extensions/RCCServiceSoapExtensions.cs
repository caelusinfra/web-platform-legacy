namespace Aisaka.Grid;

using System;
using System.Threading.Tasks;

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

using Client;
using Commands;

/// <summary>
/// Extension methods for <see cref="RCCServiceSoap"/>.
/// </summary>
public static class RCCServiceSoapExtensions
{
    private static readonly JsonSerializerSettings _JsonSerializerSettings = new JsonSerializerSettings
    {
        Converters = new JsonConverter[] { new StringEnumConverter() }
    };

    /// <inheritdoc cref="RCCServiceSoap.BatchJobEx(Job, ScriptExecution)"/>
    public static LuaValue[] BatchJobEx(this RCCServiceSoap service, Job job, GridCommand command)
    {
        var script = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return service.BatchJobEx(job, script);
    }

    /// <inheritdoc cref="RCCServiceSoap.BatchJobExAsync(Job, ScriptExecution)"/>
    public static async Task<LuaValue[]> BatchJobExAsync(this RCCServiceSoap service, Job job, GridCommand command)
    {
        var script = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return await service.BatchJobExAsync(job, script).ConfigureAwait(false);
    }

    /// <inheritdoc cref="RCCServiceSoap.ExecuteEx(string, ScriptExecution)"/>
    public static LuaValue[] ExecuteEx(this RCCServiceSoap service, string script, GridCommand command)
    {
        var scriptExecution = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return service.ExecuteEx(script, scriptExecution);
    }

    /// <inheritdoc cref="RCCServiceSoap.ExecuteExAsync(string, ScriptExecution)"/>
    public static async Task<LuaValue[]> ExecuteExAsync(this RCCServiceSoap service, string script, GridCommand command)
    {
        var scriptExecution = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return await service.ExecuteExAsync(script, scriptExecution).ConfigureAwait(false);
    }

    /// <inheritdoc cref="RCCServiceSoap.OpenJobEx(Job, ScriptExecution)"/>
    public static LuaValue[] OpenJobEx(this RCCServiceSoap service, Job job, GridCommand command)
    {
        var script = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return service.OpenJobEx(job, script);
    }

    /// <inheritdoc cref="RCCServiceSoap.OpenJobExAsync(Job, ScriptExecution)"/>
    public static async Task<LuaValue[]> OpenJobExAsync(this RCCServiceSoap service, Job job, GridCommand command)
    {
        var script = Lua.NewScript(
            Guid.NewGuid().ToString(),
            JsonConvert.SerializeObject(command, Formatting.None, _JsonSerializerSettings)
        );

        return await service.OpenJobExAsync(job, script).ConfigureAwait(false);
    }
}
