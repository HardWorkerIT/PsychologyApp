using System.Text.RegularExpressions;

namespace PsychologyApp.Application.Chat;

internal static partial class CompanionEpisodeDate
{
    [GeneratedRegex(@"\b(?:позавчера|вчера(?:шн\p{L}*)?|сегодня(?:шн\p{L}*)?|понедельник|вторник|сред[ау]|четверг|пятниц[ау]|суббот[ау]|воскресенье|day before yesterday|yesterday|today|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateWords();

    [GeneratedRegex(@"^\s*(?:(?:про|о|about|from|the one (?:from|on)|в|во|on)\s+)?(?<day>.+?)\s*[.!?…]*\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reference();

    [GeneratedRegex(@",\s*(?:а\s+)?не\s+|\s+а\s+не\s+|,\s*not\s+|\s+not\s+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CorrectionSeparator();

    internal static DateOnly? ReadMention(string text, DateOnly today)
    {
        MatchCollection matches = DateWords().Matches(text);
        return matches.Count == 1 ? Resolve(matches[0].Value, today) : null;
    }

    internal static DateOnly? ReadReference(string text, DateOnly today)
    {
        Match reference = Reference().Match(text);
        if (reference.Success)
        {
            string day = reference.Groups["day"].Value;
            Match date = DateWords().Match(day);
            if (date.Success && date.Length == day.Length)
            {
                return Resolve(day, today);
            }
        }

        return null;
    }

    internal static DateOnly? ReadCorrection(string text, DateOnly today, DateOnly current)
    {
        string[] parts = CorrectionSeparator().Split(text, 2);
        return parts.Length == 2 && ReadReference(parts[1], today) == current
            ? ReadMention(parts[0], today)
            : null;
    }

    private static DateOnly Resolve(string word, DateOnly today)
    {
        string lower = word.ToLowerInvariant();
        int days = lower switch
        {
            "позавчера" or "day before yesterday" => 2,
            "yesterday" => 1,
            _ when lower.StartsWith("вчера", StringComparison.Ordinal) => 1,
            _ => 0
        };
        DayOfWeek? weekday = lower switch
        {
            "понедельник" or "monday" => DayOfWeek.Monday,
            "вторник" or "tuesday" => DayOfWeek.Tuesday,
            "среда" or "среду" or "wednesday" => DayOfWeek.Wednesday,
            "четверг" or "thursday" => DayOfWeek.Thursday,
            "пятница" or "пятницу" or "friday" => DayOfWeek.Friday,
            "суббота" or "субботу" or "saturday" => DayOfWeek.Saturday,
            "воскресенье" or "sunday" => DayOfWeek.Sunday,
            _ => null
        };
        return today.AddDays(weekday is { } day ? -((7 + today.DayOfWeek - day) % 7) : -days);
    }
}
