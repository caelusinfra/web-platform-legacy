using System.Text.Json.Serialization;

namespace Aisaka.Dto.Universe.Requests;

public class UniverseConfigurationRequest
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}