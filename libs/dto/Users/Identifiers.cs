namespace Aisaka.Dto.Users;

public enum UserIdentifier
{
    Ip,
    Mac,
}

public class AbuseMatch
{
    public UserIdentifier type { get; set; }
    public string hash { get; set; }
    public List<long> matchedUserIds { get; set; } = new();
}
