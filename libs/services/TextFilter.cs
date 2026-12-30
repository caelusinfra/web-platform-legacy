using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Aisaka.Services;

// Rya: the old implementation from Pekora.... Wait until AI one is come :)
public class TextFilterService : ServiceBase, IService
{
    private static readonly string[] filteredWords =
    {
        "anal",
        "anally",
        "anus",
        "ballsac",
        "ballsack",
        "beastiality",
        "beastility",
        "bestiality",
        "blowjob",
        "blowjobs",
        "boner",
        "bitch",
        "boob",
        "boobies",
        "boobs",
        "breast",
        "breasts",
        "buttfuck",
        "buttfucker",
        "cock",
        "cockride",
        "cocks",
        "cocksuck",
        "cocksucked",
        "cocksucker",
        "cocksucking",
        "cocksucks",
        "condom",
        "condoms",
        "condo",
        "cum",
        "cummer ",
        "cumming",
        "cums",
        "cumshot",
        "cunilingus",
        "cunillingus",
        "cunnilingus",
        "dildo",
        "dildos",
        "dildos",
        "digga",
        "ejaculate ",
        "ejaculated ",
        "ejaculates",
        "ejaculating",
        "ejaculatings",
        "ejaculation",
        "faget",
        "fagg",
        "fag",
        "fagget",
        "fagging",
        "faggit",
        "faggot",
        "faggots",
        "faggs",
        "fagit",
        "fagot",
        "fagots",
        "fingerfuck",
        "fingerfucked",
        "fingerfucker",
        "fingerfuckers",
        "fingerfucking",
        "fingerfucks",
        "fistfuck",
        "fistfucked",
        "fistfucker",
        "fistfuckers",
        "fistfucking",
        "fistfuckings",
        "fistfucks",
        "gangbang",
        "gangbanged",
        "gangbangs",
        "gangbangs",
        "gaysex",
        "hardcoresex",
        "hitler",
        "horniest",
        "horny",
        "hotsex",
        "jackingoff",
        "jackoff",
        "jackxoff",
        "jerkxoff",
        "kidsinasanbox",
        "kkk",
        "masterbait",
        "masterbate",
        "masturbate",
        "molest",
        "mycock",
        "nazi",
        "nazis",
        "niger",
        "nigger",
        "niigger",
        "niggers",
        "niiggers",
        "ngga",
        "negger",
        "neckhurt",
        "nigga",
        "n0gga",
        "nhigga",
        "n8ggas",
        "niigga",
        "niga",
        "ni$$a",
        "ni$$as",
        "nude",
        "nudism",
        "nudist",
        "orgasim",
        "orgasims",
        "orgasm",
        "orgasms",
        "pern",
        "pecker",
        "pedo",
        "pedobear",
        "penis",
        "phonesex",
        "porn",
        "pron",
        "porno",
        "pornography",
        "goon",
        "pornos",
        "pren",
        "prostitute",
        "paygorn",
        "raip",
        "raiping",
        "rape",
        "raped",
        "raper",
        "raping",
        "rapist",
        "schlong",
        "sex",
        "sexx",
        "sexxx",
        "sexxy",
        "sexytiem",
        "sexytime",
        "slut",
        "sluts ",
        "sperm",
        "strip",
        "stripper",
        "stripperpole",
        "strippers",
        "swastika",
        "thong",
        "titties",
        "titty",
        "urcock",
        "vaggina",
        "vagina",
        "vegina",
        "vibrator",
        "wanker",
        "whore",
        "whorehouse",
        "yourcock",
        "jerkingoff",
        "jerkoff",
        "jackoff",
        "jackingoff",
        "kys",
        "killyourself",
        "killurself",
        "retard"
     };
    private static readonly Dictionary<char, char> _leetMap = new()
    {
        { '0', 'o' }, { '1', 'i' }, { '2', 'z' }, { '3', 'e' }, { '4', 'a' },
        { '5', 's' }, { '6', 'g' }, { '7', 't' }, { '8', 'b' }, { '9', 'g' },

        { '@', 'a' }, { '!', 'i' }, { '$', 's' }, { '+', 't' }, { '&', 'e' },
        { '*', 'x' }, { '|', 'l' }, { '(', 'c' }, { '[', 'c' }, { '{', 'c' },
        { '<', 'c' }, { '>', 'j' }, { '?', 'g' }, { '~', 'n' }, { '^', 'n' },
        { '#', 'h' }, { '%', 'x' }, { '/', 'y' }, { '\\', 'y' }, { '_', 'u' },
        { '-', 'h' }, { '=', 'e' }, { '`', 'l' }, { '\'', 'l' }
    };

    private static readonly Dictionary<char, char> _cyrillicMap = new()
    {
        { 'а', 'a' }, { 'б', 'b' }, { 'в', 'b' }, { 'г', 'r' }, { 'д', 'd' },
        { 'е', 'e' }, { 'з', '3' }, { 'и', 'u' }, { 'й', 'u' }, { 'к', 'k' },
        { 'л', 'n' }, { 'м', 'm' }, { 'н', 'h' }, { 'о', 'o' }, { 'п', 'n' },
        { 'р', 'p' }, { 'с', 'c' }, { 'т', 't' }, { 'у', 'y' }, { 'ф', 'f' },
        { 'х', 'x' }, { 'ц', 'u' }, { 'ч', 'h' }, { 'ш', 'w' }, { 'щ', 'w' },
        { 'ъ', 'b' }, { 'ы', 'b' }, { 'ь', 'b' }, { 'э', 'e' }, { 'ю', 'o' },
        { 'я', 'r' }, 
        { 'і', 'i' }, { 'ј', 'j' }, { 'ѕ', 's' }, { 'є', 'e' }, { 'ї', 'i' },
        { 'ґ', 'g' }, { 'ў', 'u' }, { 'ө', 'o' }, { 'ң', 'n' }, { 'ү', 'y' },
        { 'һ', 'h' }, { 'ҙ', 'z' }, { 'ҡ', 'k' }, { 'ҫ', 'c' }, { 'ә', 'a' },
        { 'А', 'A' }, { 'Б', 'B' }, { 'В', 'B' }, { 'Г', 'r' }, { 'Д', 'A' },
        { 'Е', 'E' }, { 'З', '3' }, { 'И', 'N' }, { 'Й', 'N' }, { 'К', 'K' },
        { 'Л', 'N' }, { 'М', 'M' }, { 'Н', 'H' }, { 'О', 'O' }, { 'П', 'N' },
        { 'Р', 'P' }, { 'С', 'C' }, { 'Т', 'T' }, { 'У', 'Y' }, { 'Ф', 'O' },
        { 'Х', 'X' }, { 'Ц', 'U' }, { 'Ч', 'H' }, { 'Ш', 'W' }, { 'Щ', 'W' },
        { 'Ъ', 'B' }, { 'Ы', 'B' }, { 'Ь', 'B' }, { 'Э', 'E' }, { 'Ю', 'O' },
        { 'Я', 'R' }, 
        { 'І', 'I' }, { 'Ј', 'J' }, { 'Ѕ', 'S' }, { 'Є', 'E' }, { 'Ї', 'I' },
        { 'Ґ', 'G' }, { 'Ў', 'U' }, { 'Ө', 'O' }, { 'Ң', 'N' }, { 'Ү', 'Y' },
        { 'Һ', 'H' }
    };

    private static readonly Dictionary<string, string> _emojiMap = new()
    {
        {":sob:", "😭"}, {":skull:", "💀"}, {":joy:", "😂"}, {":broken_heart:", "💔"}, {":rofl:", "🤣"}, {":tired:", "🫩"}, {":heart:", "❤️"}, {":fish:", "🐟"}, {":pray:", "🙏"}, {":fire:", "🔥"}, {":scream:", "😱"}, {":rage:", "😡"}, {":heart_eyes:", "😍"}, {":star:", "⭐"}, {":eyes:", "👀"}, {":pleading_face:", "🥺"}, {":face_holding_back_tears:", "🥹"}, {":money_mouth:", "🤑"}, {":wave:", "👋"}, {":thinking:", "🤔"}, {":sunglasses:", "😎"}, {":nerd:", "🤓"}, {":smirk:", "😏"}, {":neutral_face:", "😐"}, {":fearful:", "😨"}, {":smiling_imp:", "😈"}, {":imp:", "👿"}, {":flushed:", "😳"}, {":clown:", "🤡"}, {":face_vomiting:", "🤮"}, {":x:", "❌"}, {":cross:", "❌"}, {":check:", "✅"}, {":checkmark:", "✅"}, {":muscle:", "💪"}, {":thumbsdown:", "👎"}, {":thumbsup:", "👍"}, {":handshake:", "🤝"}, {":rightwards_hand:", "🫱"}, {":leftwards_hand:", "🫲"}, {":poop:", "💩"}, {":shit:", "💩"}, {":skull_crossbones:", "☠️"}, {":moai:", "🗿"}, {":moyai:", "🗿"}, {":grin:", "😁"}, {":face_with_raised_eyebrow:", "🤨"}, {":smiling_face_with_tear:", "🥲"}, {":grimacing:", "😬"}, {":angry:", "😠"}, {":saluting_face:", "🫡"}, {":drooling_face:", "🤤"}, {":drool:", "🤤"}, {":clap:", "👏"}, {":v:", "✌️"}, {":victory_hand:", "✌️"}, {":middle_finger:", "🖕"}, {":expressionless:", "😑"}, {":sweat_smile:", "😅"}, {":cry:", "😢"}, {":crying_face:", "😢"}, {":yawn:", "🥱"}, {":yawning_face:", "🥱"}, {":cowboy:", "🤠"}, {":boom:", "💥"}, {":100:", "💯"}, {":question:", "❓"}, {":question_mark:", "❓"}, {":exclamation:", "❗"}, {":interrobang:", "⁉️"}, {":bangbang:", "‼️"}, {":sleepy:", "😪"}, {":sleepy_face:", "😪"}, {":sleeping:", "😴"}, {":sleeping_face:", "😴"}, {":laughing:", "😆"}, {":smile:", "😄"}
    };
    private static readonly Regex _emojiRegex = new(
        string.Join("|", _emojiMap.Keys.Select(Regex.Escape)),
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex _filteredWordsRegex = new(
        $@"\b(?:{string.Join("|", filteredWords
            .Select(w => w.Trim().ToLowerInvariant())
            .Distinct()
            .OrderByDescending(w => w.Length)
            .Select(Regex.Escape))})\b",
        RegexOptions.Compiled);

    public string ReplaceEmojis(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        return _emojiRegex.Replace(input, m => _emojiMap[m.Value.ToLowerInvariant()]);
    }

    public string FilterText(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        string normalized = input.Normalize(NormalizationForm.FormKD);

        StringBuilder sb = new StringBuilder(normalized.Length);
        foreach (char c in normalized)
        {
            if (char.IsWhiteSpace(c))
            {
                sb.Append(' ');
                continue;
            }
            if (c == '#' || c == '.' || c == '*') continue;

            char lowerC = char.ToLower(c);
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;

            if (_leetMap.TryGetValue(lowerC, out char leetVal))
            {
                sb.Append(leetVal);
                continue;
            }

            if (_cyrillicMap.TryGetValue(lowerC, out char cyrVal))
            {
                sb.Append(cyrVal);
                continue;
            }
            sb.Append(lowerC);
        }

        string cleanedInput = sb.ToString();

        if (_filteredWordsRegex.IsMatch(cleanedInput))
        {
            return new string('#', input.Length);
        }

        return input;
    }

    public bool IsReusable()
    {
        return true;
    }

    public bool IsThreadSafe()
    {
        return true;
    }
}
