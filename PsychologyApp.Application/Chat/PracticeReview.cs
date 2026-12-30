using System.Globalization;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

// One entry per rated practice. No free text or conversation fragments in this history.
internal sealed record PracticeReview(long At, TechniqueId Practice, CompanionEmotion Emotion, int Immediate, int? Later)
{
    internal const string Key = "practice_reviews";
    private const int Limit = 100;

    internal static PracticeReview[] Read(string? stored, DateTime now)
    {
        if (string.IsNullOrEmpty(stored) || stored.Length > 24000)
        {
            return [];
        }

        List<PracticeReview> rows = [];
        foreach (string row in stored.Split(';', Limit + 1))
        {
            if (row.Split(',') is [var at, var practice, var emotion, var immediate, var later]
                && long.TryParse(at, CultureInfo.InvariantCulture, out long ticks)
                && ticks <= now.Ticks && ticks > now.Ticks - TimeSpan.TicksPerDay * 30
                && Enum.TryParse(practice, out TechniqueId id) && Enum.IsDefined(id)
                && Enum.TryParse(emotion, out CompanionEmotion feeling) && Enum.IsDefined(feeling)
                && immediate is "-1" or "0" or "1" && later is "" or "-1" or "0" or "1" or "skip")
            {
                rows.Add(new(ticks, id, feeling, Score(immediate), later switch { "" => null, "skip" => 2, _ => Score(later) }));
            }
        }
        return rows.OrderByDescending(r => r.At).Take(Limit).ToArray();
    }

    private static int Score(string value) => value switch { "1" => 1, "-1" => -1, _ => 0 };

    internal static string Write(IEnumerable<PracticeReview> rows) =>
        string.Join(';', rows.Take(Limit).Select(r => FormattableString.Invariant(
            $"{r.At},{r.Practice},{r.Emotion},{r.Immediate},{(r.Later == 2 ? "skip" : r.Later?.ToString(CultureInfo.InvariantCulture))}")));

    internal bool Due(DateTime now) => Later is null && now.Ticks - At is >= 12 * TimeSpan.TicksPerHour and <= 3 * TimeSpan.TicksPerDay;

    internal int Effect => Later is null or 2 ? Immediate : Later.Value;

    internal static string Summary(IEnumerable<PracticeReview> history, DateTime now, bool english)
    {
        var week = history.Where(r => now.Ticks - r.At < 7 * TimeSpan.TicksPerDay).ToArray();
        if (week.Length == 0)
        {
            return english ? "No practice ratings in this chat history in the last 7 days."
                : "За 7 дней нет оценок практик из чата.";
        }

        int better = week.Count(r => r.Immediate > 0);
        int answered = week.Count(r => r.Later is -1 or 0 or 1);
        int kept = week.Count(r => r.Later == 1);
        int worse = week.Count(r => r.Later == -1);
        string line = english ? $"Last 7 days · {week.Length} rated practices, better immediately {better}."
            : $"За 7 дней оценено практик — {week.Length}, сразу легче {better}.";
        if (answered == 0)
        {
            return line;
        }
        return line + (english
            ? $" Follow-ups {answered} · better later {kept}, unchanged {answered - kept - worse}, worse later {worse}."
            : $" Повторных оценок — {answered}. Позже легче {kept}, без изменений {answered - kept - worse}, позже хуже {worse}.");
    }
}
