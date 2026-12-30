using Aisaka.Models.Users;

namespace Aisaka.Dto.Users;

public class UserMembershipEntry
{
    public long userId { get; set; }
    public MembershipType membershipType { get; set; }
    public DateTime createdAt { get; set; }
    public DateTime updatedAt { get; set; }
}

public class DiscordMembershipEntry
{
    public long discordId { get; set; }
    public long userId { get; set; }
    public MembershipType membershipType { get; set; }
}

public class MembershipMetadata
{
    private static List<MembershipMetadata> _membershipMetadata = new()
    {
        new MembershipMetadata(MembershipType.None, "None", 25, Period.Daily),
        new MembershipMetadata(MembershipType.BuildersClub, "Builders Club", 50, Period.Daily),
        new MembershipMetadata(MembershipType.TurboBuildersClub, "Turbo Builders Club", 100, Period.Daily),
        new MembershipMetadata(MembershipType.OutrageousBuildersClub, "Outrageous Builders Club", 150, Period.Daily),
        new MembershipMetadata(MembershipType.Premium, "Premium", 200, Period.Daily),
    };

    public static MembershipMetadata GetMetadata(MembershipType membershipType)
    {
        var result = _membershipMetadata.Find(v => v.membershipType == membershipType);
        if (result == null)
            throw new ArgumentException("Invalid " + nameof(membershipType));
        return result;
    }

    public MembershipMetadata(MembershipType type, string displayName, long robux, Period Period)
    {
        this.membershipType = type;
        this.robux = robux;
        this.displayName = displayName;
        this.time = Period;
    }
    
    public enum Period
    {
        None,
        Daily,
        // todo: remove, unless we ever decide to do premium as monthly (the way it should be)
        Monthly,
    }
    public Period time { get; set; }
    public long robux { get; set; }
    public MembershipType membershipType { get; set; }
    public string displayName { get; set; }
}