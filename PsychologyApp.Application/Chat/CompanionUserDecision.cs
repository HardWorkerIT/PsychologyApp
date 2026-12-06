using System.Text.Json;
using System.Text.RegularExpressions;
using PsychologyApp.Application.Conversation;

namespace PsychologyApp.Application.Chat;

internal sealed record CompanionDecisionOption(string Label, string? Fact = null, bool Excluded = false);

internal sealed partial record CompanionUserDecision(
    IReadOnlyList<CompanionDecisionOption> Options, string? Criterion = null, int? Selected = null, string? Outcome = null)
{
    private const int MaxTextLength = 140;
    private static readonly char[] SentenceBreaks = ['.', '!', '?', ';', '…', '\r', '\n'];

    [GeneratedRegex(@"^(?:сравни(?:те)?|помоги(?:те)? (?:сравнить|выбрать)|что лучше|compare|help me (?:choose|compare|decide)|which is better)(?:\s*[:,]\s*|\s+)(?<options>.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Choice();

    [GeneratedRegex(@"\s*,\s*(?:(?:или|либо|or)\s+)?|\s+(?:или|либо|or)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Separator();

    [GeneratedRegex(@"^(?:(?:критерий|важно|главное|приоритет|priority|criterion)\s*:\s*|(?:мне важно|для меня важно|what matters to me is|my priority is),?\s+)(?<detail>.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CriterionClause();

    [GeneratedRegex(@"^(?:вариант|option)\s+(?<number>[1-9])\s*:\s*(?<detail>.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FactClause();

    [GeneratedRegex(@"^(?:вариант|option) (?<number>[1-9]) (?<status>отпадает|недоступен|больше недоступен|снова возможен|снова доступен|is off the table|is unavailable|is no longer possible|is possible again|is available again)$", RegexOptions.CultureInvariant)]
    private static partial Regex Availability();

    [GeneratedRegex(@"^(?:(?:я )?(?<act>выбрал[аи]?|выбираю|попробовал[аи]?|попробую)|i (?<act>chose|choose|tried|will try)) (?:the )?(?:(?:вариант|option) (?<number>[1-9])|(?<ordinal>первый|второй|третий|first|second|third) (?:вариант|option))(?<result>.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Selection();

    [GeneratedRegex(@"^(?:(?:я )?не могу|i cant|i cannot|(?:уже )?нельзя) (?<label>.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex CannotDo();

    [GeneratedRegex(@"^(?:(?:займет|потребует|takes|will take) )?(?<number>[1-9][0-9]{0,2}) (?<unit>минут(?:а|ы)?|час(?:а|ов)?|minutes?|hours?)$", RegexOptions.CultureInvariant)]
    private static partial Regex Duration();

    internal static CompanionUserDecision? ReadChoice(string text)
    {
        if (!text.Contains(':') && !text.Contains(" или ", StringComparison.OrdinalIgnoreCase)
            && !text.Contains(" or ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (string part in Parts(text))
        {
            Match match = Choice().Match(part);
            if (!match.Success)
            {
                continue;
            }

            string[] labels = Separator().Split(match.Groups["options"].Value.Trim());
            if (labels.Length is < 2 or > 3 || labels.Any(label => !IsValidText(label))
                || labels.Select(UtteranceText.Normalize).Distinct(StringComparer.Ordinal).Count() != labels.Length)
            {
                return null;
            }

            return new CompanionUserDecision(labels.Select(label => new CompanionDecisionOption(label)).ToArray());
        }

        return null;
    }

    internal CompanionUserDecision? ReadUpdate(string text, out bool ambiguous, out bool unavailable)
    {
        ambiguous = false;
        unavailable = false;
        CompanionUserDecision updated = this;
        foreach (string part in Parts(text))
        {
            if (updated.ApplyClause(part, out ambiguous, out unavailable) is not { } next)
            {
                return unavailable ? updated : null;
            }

            updated = next;
        }

        return ReferenceEquals(this, updated) ? null : updated;
    }

    internal CompanionUserDecision AddInitialContext(string text)
    {
        CompanionUserDecision result = this;
        foreach (string part in Parts(text))
        {
            result = result.ApplyClause(part, out _, out _) ?? result;
        }

        return result;
    }

    private CompanionUserDecision? ApplyClause(string part, out bool ambiguous, out bool unavailable)
    {
        ambiguous = false;
        unavailable = false;
        Match criterion = CriterionClause().Match(part);
        if (criterion.Success && IsValidText(criterion.Groups["detail"].Value))
        {
            return this with { Criterion = criterion.Groups["detail"].Value };
        }

        Match fact = FactClause().Match(part);
        if (fact.Success && IsValidText(fact.Groups["detail"].Value))
        {
            return UpdateOption(Index(fact), option => option with { Fact = fact.Groups["detail"].Value }, out ambiguous);
        }

        string normalized = UtteranceText.Normalize(part);
        Match availability = Availability().Match(normalized);
        if (availability.Success)
        {
            bool excluded = availability.Groups["status"].Value is not ("снова возможен" or "снова доступен" or "is possible again" or "is available again");
            return UpdateOption(Index(availability), option => option with { Excluded = excluded }, out ambiguous);
        }

        Match selection = Selection().Match(normalized);
        if (selection.Success)
        {
            int index = Index(selection);
            if (index >= Options.Count)
            {
                ambiguous = true;
                return null;
            }

            string result = selection.Groups["result"].Value.Trim();
            string? outcome = ReadOutcome(result);
            if (result.Length > 0 && outcome is null)
            {
                return null;
            }

            string action = selection.Groups["act"].Value;
            if (Options[index].Excluded && (outcome is null || action is ("выбираю" or "попробую" or "choose" or "will try")))
            {
                unavailable = true;
                return null;
            }

            return this with { Selected = index, Outcome = outcome };
        }

        if (Selected is not null && ReadOutcome(normalized) is { } reportedOutcome)
        {
            return this with { Outcome = reportedOutcome };
        }

        Match cannot = CannotDo().Match(normalized);
        string? blocked = cannot.Success ? cannot.Groups["label"].Value
            : normalized is "встречу нельзя перенести" or "встречу уже нельзя перенести" ? "перенести встречу" : null;
        if (blocked is not null)
        {
            int[] matches = Enumerable.Range(0, Options.Count).Where(index =>
                UtteranceText.Normalize(Options[index].Label).Equals(blocked, StringComparison.Ordinal)).ToArray();
            if (matches is [var index])
            {
                return UpdateOption(index, option => option with { Excluded = true }, out ambiguous);
            }
        }

        return null;
    }

    private static string? ReadOutcome(string text) => text switch
    {
        "получилось частично" or "it partly worked" or "it worked in part" => "partial",
        "получилось" or "it worked" => "done",
        "не получилось" or "it didnt work" or "it did not work" => "failed",
        _ => null
    };

    private CompanionUserDecision? UpdateOption(int index, Func<CompanionDecisionOption, CompanionDecisionOption> update, out bool ambiguous)
    {
        ambiguous = index >= Options.Count;
        if (ambiguous)
        {
            return null;
        }

        CompanionDecisionOption[] options = [.. Options];
        options[index] = update(options[index]);
        bool removedSelection = Selected == index && options[index].Excluded && Outcome is null;
        return this with { Options = options, Selected = removedSelection ? null : Selected };
    }

    private static int Index(Match match) => match.Groups["number"].Success
        ? match.Groups["number"].Value[0] - '1'
        : match.Groups["ordinal"].Value switch { "first" or "первый" => 0, "second" or "второй" => 1, _ => 2 };

    private static IEnumerable<string> Parts(string text) => UtteranceText.WithoutQuotedSpeech(text)
        .Split(SentenceBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(part => part.Length > 0);

    private static bool IsValidText(string? value) => value is { Length: > 0 and <= MaxTextLength }
        && value.Any(char.IsLetterOrDigit) && !value.Any(char.IsControl);

    internal string Describe(bool english, bool includeSelection = true)
    {
        if (includeSelection && Selected is { } selected)
        {
            string label = Options[selected].Label;
            return (Outcome, english) switch
            {
                ("partial", true) => $"You tried «{label}». Which part worked?",
                ("partial", false) => $"Вы попробовали «{label}». Какая часть получилась?",
                ("done", true) => $"You tried «{label}» and it worked. What helped?",
                ("done", false) => $"Вы попробовали «{label}», и получилось. Что помогло?",
                ("failed", true) => $"You tried «{label}» and it didn’t work. What got in the way?",
                ("failed", false) => $"Вы попробовали «{label}», и не получилось. Что помешало?",
                (_, true) => $"The option you named is «{label}». What would be a small next step?",
                _ => $"Вы назвали вариант «{label}». Каким мог бы быть небольшой следующий шаг?"
            };
        }

        string options = string.Join('\n', Options.Select((option, index) =>
            $"{index + 1}. «{option.Label}»"
            + (option.Fact is { } fact ? $" — {fact}" : "")
            + (option.Excluded ? english ? " (ruled out)" : " (отпадает)" : "")));
        string criterion = Criterion is null ? ""
            : english ? $"Your criterion is «{Criterion}».\n" : $"Ваш критерий — «{Criterion}».\n";
        CompanionDecisionOption[] available = Options.Where(option => !option.Excluded).ToArray();
        string prompt = (available.Length, english) switch
        {
            (0, true) => "None of these fits the conditions you gave. Is there another option you want to consider?",
            (0, false) => "Все названные варианты отпадают. Есть другой вариант, который вы готовы рассмотреть?",
            (1, true) => $"Of the options you gave, «{available[0].Label}» remains. Does it fit your situation?",
            (1, false) => $"Из названных остаётся «{available[0].Label}». Подходит ли он в вашей ситуации?",
            _ when Fastest(available) is { } quickest => english
                ? $"By the durations you gave, «{quickest.Label}» takes the least time. Does it work for you?"
                : $"По вашим оценкам, «{quickest.Label}» займёт меньше всего времени. Подходит ли вам этот вариант?",
            (_, true) when Criterion is not null => "Which option best meets your criterion?",
            (_, false) when Criterion is not null => "Какой вариант лучше отвечает вашему критерию?",
            (_, true) => "What matters most to you in this choice?",
            _ => "Что для вас важнее в этом выборе?"
        };
        return $"{criterion}{options}\n{prompt}";
    }

    private CompanionDecisionOption? Fastest(IReadOnlyList<CompanionDecisionOption> options)
    {
        if (Criterion is null || UtteranceText.Normalize(Criterion) is not
            ("потратить меньше времени" or "что быстрее" or "меньше времени" or "spend less time" or "least time" or "fastest option"))
        {
            return null;
        }

        CompanionDecisionOption? quickest = null;
        int minimum = int.MaxValue;
        foreach (CompanionDecisionOption option in options)
        {
            if (option.Fact is null || Duration().Match(UtteranceText.Normalize(option.Fact)) is not { Success: true } duration)
            {
                return null;
            }

            int amount = int.Parse(duration.Groups["number"].ValueSpan, System.Globalization.CultureInfo.InvariantCulture);
            string unit = duration.Groups["unit"].Value;
            int minutes = unit.StartsWith("час", StringComparison.Ordinal) || unit.StartsWith("hour", StringComparison.Ordinal)
                ? amount * 60 : amount;
            if (minutes < minimum)
            {
                minimum = minutes;
                quickest = option;
            }
            else if (minutes == minimum)
            {
                quickest = null;
            }
        }

        return quickest;
    }

    internal static void Write(Utf8JsonWriter writer, CompanionUserDecision? decision)
    {
        if (decision is null)
        {
            return;
        }

        writer.WriteStartObject("userDecision");
        writer.WriteString("criterion", decision.Criterion);
        if (decision.Selected is { } selected)
        {
            writer.WriteNumber("selected", selected);
            writer.WriteString("outcome", decision.Outcome);
        }

        writer.WriteStartArray("options");
        foreach (CompanionDecisionOption option in decision.Options)
        {
            writer.WriteStartObject();
            writer.WriteString("label", option.Label);
            writer.WriteString("fact", option.Fact);
            writer.WriteBoolean("excluded", option.Excluded);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    internal static CompanionUserDecision? Read(JsonElement parent)
    {
        if (!parent.TryGetProperty("userDecision", out JsonElement decision) || decision.ValueKind != JsonValueKind.Object
            || !decision.TryGetProperty("options", out JsonElement options) || options.ValueKind != JsonValueKind.Array
            || options.GetArrayLength() is < 2 or > 3)
        {
            return null;
        }

        List<CompanionDecisionOption> values = [];
        foreach (JsonElement option in options.EnumerateArray())
        {
            if (option.ValueKind != JsonValueKind.Object || ReadText(option, "label") is not { } label)
            {
                return null;
            }

            values.Add(new(label, ReadText(option, "fact"),
                option.TryGetProperty("excluded", out JsonElement excluded) && excluded.ValueKind == JsonValueKind.True));
        }

        int? selected = decision.TryGetProperty("selected", out JsonElement selection) && selection.ValueKind == JsonValueKind.Number
            && selection.TryGetInt32(out int index) && index >= 0 && index < values.Count ? index : null;
        string? outcome = selected is not null && ReadText(decision, "outcome") is ("partial" or "done" or "failed") and { } result ? result : null;
        return new(values, ReadText(decision, "criterion"), selected, outcome);
    }

    private static string? ReadText(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
        && value.GetString() is { } text && IsValidText(text) ? text : null;
}
