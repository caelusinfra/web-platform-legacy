using NetCord;
using Aisaka.Models.Users;

namespace Aisaka.Web.Discord;

internal static class Emojis
{
    private static readonly Dictionary<MembershipType, (ulong Id, string Name)> Membership = new()
    {
        { MembershipType.BuildersClub,           (1509173795519467560, "BC")      },
        { MembershipType.TurboBuildersClub,      (1509173798937690192, "TBC")     },
        { MembershipType.OutrageousBuildersClub, (1509173797058646148, "OBC")     },
        { MembershipType.Premium,                (1509173800615411742, "Premium") },
    };

    private const ulong AisakaEmojiId = 1509187357377826968;
    private const string AisakaEmojiName = "Administrator";

    internal static EmojiProperties? GetMembershipEmoji(MembershipType type) =>
        Membership.TryGetValue(type, out var e) ? EmojiProperties.Custom(e.Id) : null;

    internal static string GetMembershipEmojiString(MembershipType type) =>
        Membership.TryGetValue(type, out var e) ? $"<:{e.Name}:{e.Id}>" : "";

    internal static string AisakaEmoji() =>
        $"<:{AisakaEmojiName}:{AisakaEmojiId}>";
}
