using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.Conversation;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionUserDecisionFinalTests
{
    [Theory]
    [InlineData(false, "Сравни: проверить черновик или перечитать справку. Критерий: меньше времени.", "Вариант 1: займёт 12 минут. Вариант 2: займёт 1 час.", "«проверить черновик» займёт меньше всего времени")]
    [InlineData(true, "Compare: check the draft or reread the guide. Criterion: least time.", "Option 1: takes 12 minutes. Option 2: takes 1 hour.", "«check the draft» takes the least time")]
    public void Can_compare_durations_in_different_units(bool english, string request, string facts, string conclusion)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;

        Assert.Contains(conclusion, Output(Say(chat, Reload(state), facts)), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Сравни: перечитать заметку или проверить письмо. Критерий: меньше времени.", "Вариант 1: 60 минут. Вариант 2: 1 час.", "займёт меньше всего времени")]
    [InlineData(true, "Compare: reread the note or check the email. Criterion: least time.", "Option 1: 60 minutes. Option 2: 1 hour.", "takes the least time")]
    public void Does_not_pick_a_winner_when_the_facts_are_tied(bool english, string request, string facts, string conclusion)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        string output = Output(Say(chat, Reload(state), facts));

        Assert.DoesNotContain(conclusion, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "60 minutes" : "60 минут", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Сравни: согласовать текст или отложить отправку.", "Он сказал: «Вариант 1 отпадает».", "Критерий: согласование.", "(отпадает)")]
    [InlineData(true, "Compare: get the text approved or defer sending it.", "He said: “Option 1 is off the table.”", "Priority: approval.", "(ruled out)")]
    public void Quoted_availability_does_not_change_the_users_decision(
        bool english, string request, string quote, string criterion, string exclusion)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        state = Say(chat, state, quote).State;
        string output = Output(Say(chat, Reload(state), criterion));

        Assert.DoesNotContain(exclusion, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "get the text approved" : "согласовать текст", output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Сравни: обсудить заметку или дописать комментарий.", "Другая тема.", "Вариант 2 отпадает.", "обсудить заметку")]
    [InlineData(true, "Compare: discuss the note or add a comment.", "New topic.", "Option 2 is unavailable.", "discuss the note")]
    public void An_undated_decision_is_not_carried_into_a_new_topic(bool english, string request, string topic, string update, string oldLabel)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        state = Say(chat, state, topic).State;

        Assert.DoesNotContain(oldLabel, Output(Say(chat, Reload(state), update)), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Сравни: показать макет или отправить резюме.", "Вариант 1 отпадает. Вариант 2 отпадает.", "Вариант 2 снова возможен.", "Все названные варианты отпадают", "остаётся «отправить резюме»")]
    [InlineData(true, "Compare: show the mockup or send a summary.", "Option 1 is unavailable. Option 2 is unavailable.", "Option 2 is available again.", "None of these fits", "«send a summary» remains")]
    public void Availability_can_be_corrected_after_all_options_were_excluded(
        bool english, string request, string blocked, string correction, string none, string one)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        CompanionReply impossible = Say(chat, Reload(state), blocked);
        Assert.Contains(none, Output(impossible), StringComparison.OrdinalIgnoreCase);

        Assert.Contains(one, Output(Say(chat, Reload(impossible.State), correction)), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Что лучше: пересмотреть текст или обсудить его?", "Я выбрала второй вариант.", "Получилось частично.", "обсудить его", "Какая часть получилась")]
    [InlineData(true, "Which is better: revise the text or discuss it?", "I chose the second option.", "It partly worked.", "discuss it", "Which part worked")]
    [InlineData(false, "Сравни: исправить текст или обсудить его.", "Я выбрала вариант 2.", "Не получилось.", "обсудить его", "Что помешало?")]
    [InlineData(true, "Compare: revise the text or discuss it.", "I chose option 2.", "It worked.", "discuss it", "What helped?")]
    public void Saves_a_selection_for_a_later_result(bool english, string request, string selected, string result, string label, string question)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        state = Say(chat, Reload(state), selected).State;
        string output = Output(Say(chat, Reload(state), result));

        Assert.Contains(label, output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(question, output, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(false, "Сравни: показать макет или отправить резюме.", "Вариант 1 отпадает.", "Я выбираю вариант 1.", "остаётся «отправить резюме»")]
    [InlineData(true, "Compare: show the mockup or send a summary.", "Option 1 is unavailable.", "I choose option 1.", "«send a summary» remains")]
    [InlineData(true, "Compare: show the mockup or send a summary.", "Option 1 is unavailable.", "I chose option 1.", "«send a summary» remains")]
    public void Does_not_accept_a_new_selection_of_an_excluded_option(
        bool english, string request, string availability, string selection, string remaining)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new(), request).State;
        state = Say(chat, state, availability).State;

        Assert.Contains(remaining, Output(Say(chat, Reload(state), selection)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Can_report_a_past_attempt_even_if_the_option_is_now_unavailable()
    {
        CompanionDialogue chat = Create(true);
        CompanionState state = Say(chat, new(), "Compare: show the mockup or send a summary.").State;
        state = Say(chat, state, "Option 1 is unavailable.").State;

        string reply = Output(Say(chat, Reload(state), "I tried option 1, it did not work."));

        Assert.Contains("You tried «show the mockup»", reply, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("What got in the way?", reply, StringComparison.OrdinalIgnoreCase);
    }

    private static CompanionDialogue Create(bool english) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(13));

    private static CompanionReply Say(CompanionDialogue chat, CompanionState state, string text) =>
        chat.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionState Reload(CompanionState state) => CompanionState.Deserialize(state.Serialize());
    private static string Output(CompanionReply reply) => string.Join(' ', reply.Messages);
}
