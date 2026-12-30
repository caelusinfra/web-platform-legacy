using NetCord;
using Aisaka.Models.Users;
//hi

namespace Aisaka.Web.Discord.Commands.Membership;

internal static class Roles
{
    internal static readonly Dictionary<ulong, MembershipType> RoleToMembership = new()
    {
        { 1422976806285213737, MembershipType.BuildersClub },
        { 1422977309006237928, MembershipType.TurboBuildersClub },
        { 1491833145194975445, MembershipType.OutrageousBuildersClub },
        { 1411058503162003568, MembershipType.Premium },
        { 1412842362543280188, MembershipType.Premium },
    };

    private static readonly HashSet<ulong> testrole = new()
    {
        1454187621797597296,
    };

    internal static List<MembershipType> GetAvailableMemberships(IReadOnlyList<ulong> roleIds)
    {
        if (roleIds.Any(id => testrole.Contains(id)))
            return RoleToMembership.Values.Distinct().ToList();
        return RoleToMembership
            .Where(kvp => roleIds.Contains(kvp.Key))
            .Select(kvp => kvp.Value)
            .Distinct()
            .ToList();
    }

    internal static MembershipType GetReconciledMembership(IReadOnlyList<ulong> roleIds, MembershipType stored)
    {
        if (stored == MembershipType.None)
            return MembershipType.None;

        var available = GetAvailableMemberships(roleIds);
        if (available.Contains(stored))
            return stored;

        return available.Count > 0 ? available.Max() : MembershipType.None;
    }

    internal static EmojiProperties? GetEmoji(MembershipType type) =>
        Emojis.GetMembershipEmoji(type);

    internal static string GetEmojiString(MembershipType type) =>
        Emojis.GetMembershipEmojiString(type);
}
