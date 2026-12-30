using System.Text.Json.Serialization;

namespace Aisaka.Dto.ClientSettings.Responses;

public class ClientApplicationSettingsResponse
{
    [JsonPropertyName("applicationSettings")]
    public Dictionary<string, object> ApplicationSettings { get; set; }
}