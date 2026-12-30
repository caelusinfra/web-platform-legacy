namespace Aisaka.Dto.TextFilter;

public class TextFilterResponse
{
    public string message { get; set; }
    public bool success { get; set; }
    public Dictionary<string, string> data { get; set; }
}