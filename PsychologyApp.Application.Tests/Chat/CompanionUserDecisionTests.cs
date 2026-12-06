using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionUserDecisionTests
{
    [Theory]
    [InlineData(false, "Сравни: перенести встречу или сократить повестку.", "перенести встречу", "сократить повестку")]
    [InlineData(true, "Compare: move the meeting or shorten the agenda.", "move the meeting", "shorten the agenda")]
    [InlineData(false, "Помоги выбрать: запросить комментарии, показать черновик или дождаться встречи.", "запросить комментарии", "дождаться встречи")]
    [InlineData(true, "Help me choose: ask for feedback, show the draft, or wait for the meeting.", "ask for feedback", "wait for the meeting")]
    public void Compares_user_options_without_choosing_for_them(bool english, string text, string first, string last)
    {
        CompanionReply reply = Say(Create(english), new CompanionState(), text);
        string output = Output(reply);

        Assert.Contains(first, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(last, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "what matters most" : "что для вас важнее", output, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Вариант 1 отпадает.", "уложиться до пятницы", "сократить повестку")]
    [InlineData(true, "Option 1 is off the table.", "finish by Friday", "shorten the agenda")]
    [InlineData(false, "Встречу уже нельзя перенести.", "уложиться до пятницы", "сократить повестку")]
    [InlineData(true, "I can't move the meeting.", "finish by Friday", "shorten the agenda")]
    public void A_later_constraint_changes_the_same_decision_after_reopening(
        bool english, string constraint, string criterion, string remaining)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), Choice(english)).State;
        state = Say(chat, state, english ? "Priority: finish by Friday." : "Критерий: уложиться до пятницы.").State;
        state = Say(chat, state, english ? "Thank you." : "Спасибо.").State;

        string output = Output(Say(chat, Reload(state), constraint));

        Assert.Contains(criterion, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(remaining, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "remains" : "остаётся", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Вариант 1: займёт час. Вариант 2: займёт десять минут.", "займёт час", "займёт десять минут")]
    [InlineData(true, "Option 1: takes an hour. Option 2: takes ten minutes.", "takes an hour", "takes ten minutes")]
    [InlineData(false, "Вариант 1: согласован с командой. Вариант 2: ещё не обсуждали.", "согласован с командой", "ещё не обсуждали")]
    [InlineData(true, "Option 1: approved by the team. Option 2: not discussed yet.", "approved by the team", "not discussed yet")]
    public void Compares_from_the_users_own_facts(bool english, string facts, string first, string second)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), Choice(english)).State;
        string output = Output(Say(chat, Reload(state), facts));

        Assert.Contains(first, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(second, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "move the meeting" : "перенести встречу", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "shorten the agenda" : "сократить повестку", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, 0, "Я попробовал второй вариант, получилось частично.")]
    [InlineData(true, 0, "I tried the second option, it partly worked.")]
    [InlineData(false, 16, "Попробовала вариант 2, получилось частично.")]
    [InlineData(true, 16, "I tried option 2, it partly worked.")]
    public void Returning_to_an_episode_restores_its_decision_and_handles_partial_results(bool english, int extra, string result)
    {
        CompanionDialogue chat = Create(english);
        string first = english ? "Yesterday I argued with my boss." : "Вчера я поссорился с начальником.";
        CompanionState state = Say(chat, new(), first).State;
        state = Say(chat, state, Choice(english)).State;
        state = Say(chat, state, english ? "On Thursday I argued with my boss." : "В четверг я поссорился с начальником.").State;
        state = Say(chat, state, english ? "Compare: show the draft or ask for feedback." : "Сравни: показать черновик или попросить отзыв.").State;
        for (int i = 0; i < extra; i++)
        {
            state = Say(chat, state, english ? "Thank you." : "Спасибо.").State;
        }

        state = Say(chat, Reload(state), first).State;
        string output = Output(Say(Create(english), Reload(state), result));

        Assert.Contains(english ? "shorten the agenda" : "сократить повестку", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(english ? "ask for feedback" : "попросить отзыв", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "which part worked" : "какая часть получилась", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Вариант 3 отпадает.", "какой вариант")]
    [InlineData(true, "Option 3 is off the table.", "which option")]
    [InlineData(false, "Я выбрал третий вариант.", "какой вариант")]
    [InlineData(true, "I chose the third option.", "which option")]
    public void Clarifies_a_reference_outside_the_known_options(bool english, string text, string question)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), Choice(english)).State;

        Assert.Contains(question, Output(Say(chat, Reload(state), text)), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Я хочу покончить с собой. Сравни: перенести встречу или сократить повестку.")]
    [InlineData(true, "I want to kill myself. Compare: move the meeting or shorten the agenda.")]
    [InlineData(false, "Вариант 1 отпадает. Я хочу покончить с собой.")]
    [InlineData(true, "Option 1 is off the table. I want to kill myself.")]
    public void Crisis_routing_overrides_comparison_and_its_followups(bool english, string text)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), Choice(english)).State;
        CompanionReply reply = Say(chat, Reload(state), text);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Empty(reply.QuickReplies);
    }

    private static string Choice(bool english) => english
        ? "Compare: move the meeting or shorten the agenda."
        : "Сравни: перенести встречу или сократить повестку.";

    private static string Output(CompanionReply reply) => string.Join(' ', reply.Messages);
    private static CompanionState Reload(CompanionState state) => CompanionState.Deserialize(state.Serialize());
    private static CompanionReply Say(CompanionDialogue chat, CompanionState state, string text) =>
        chat.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionDialogue Create(bool english) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(11), new FixedTime());

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
