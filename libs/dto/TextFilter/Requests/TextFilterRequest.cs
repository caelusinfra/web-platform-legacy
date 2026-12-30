namespace Aisaka.Dto.TextFilter;

public class TextFilterRequest
{
    public string text { get; set; }
    public long userId { get; set; }
    public string context { get; set; }
}