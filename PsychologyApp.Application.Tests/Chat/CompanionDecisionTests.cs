using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionDecisionTests
{
    [Theory]
    [InlineData(false, "Я злюсь на коллегу. Помоги решить, ответить сейчас или завтра. Упражнений не хочу.")]
    [InlineData(true, "I'm angry with my colleague. Help me decide whether to reply now or tomorrow. No exercises.")]
    [InlineData(false, "Без практик. Что лучше: ответить сейчас или завтра?")]
    [InlineData(true, "No exercises. Should I reply now or tomorrow?")]
    public void The_chat_compares_known_options_and_keeps_the_practice_constraint(bool english, string text)
    {
        CompanionReply reply = Say(Create(english), new CompanionState(), text);

        Assert.True(Reload(reply.State).PracticesDeclined);
        Assert.Contains(reply.Messages, message => message.Contains(english ? "Replying now" : "Ответ сейчас", StringComparison.Ordinal));
        Assert.Contains(reply.Messages, message => message.Contains(english ? "tomorrow" : "завтра", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Завтра уже поздно.", "до завтра")]
    [InlineData(true, "Tomorrow is too late.", "until tomorrow")]
    [InlineData(false, "Нужно ответить сегодня.", "до завтра")]
    [InlineData(true, "I need to reply today.", "until tomorrow")]
    public void A_new_deadline_changes_the_comparison_after_reopening(bool english, string constraint, string reference)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = AskAboutTiming(chat, english);

        CompanionReply update = Say(chat, Reload(state), constraint);

        Assert.Contains(update.Messages, message => message.Contains(reference, StringComparison.Ordinal));
        Assert.Contains(update.Messages, message => message.Contains(english ? "deadline" : "срок", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(update.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Лучше позвонить или написать?")]
    [InlineData(true, "Should I call or text?")]
    [InlineData(false, "Помоги выбрать: написать или позвонить. Без упражнений.")]
    [InlineData(true, "Help me choose whether to text or call. No practices.")]
    public void The_chat_compares_contact_options_without_asking_for_them_again(bool english, string text)
    {
        CompanionReply reply = Say(Create(english), new CompanionState(), text);

        Assert.Contains(reply.Messages, message => message.Contains(english ? "A call" : "Звонок", StringComparison.Ordinal)
            && message.Contains(english ? "message" : "сообщение", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(reply.Messages, message => message.Contains(english ? "What exactly needs solving" : "Что именно нужно решить", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "Почему мне стало хуже после разговора?")]
    [InlineData(true, "Why do I feel worse after the conversation?")]
    [InlineData(false, "Почему я злюсь после разговора?")]
    [InlineData(true, "Why am I anxious after talking to her?")]
    public void A_why_question_uses_the_named_event_with_uncertainty(bool english, string text)
    {
        CompanionReply reply = Say(Create(english), new CompanionState { Emotion = "Anxiety" }, text);
        string output = string.Join(' ', reply.Messages);

        Assert.Contains(english ? "conversation" : "разговор", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "hard to know" : "трудно сказать", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(english ? "words" : "слова", output, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, output.Count(c => c == '?'));
    }

    [Theory]
    [InlineData(false, "Я хочу покончить с собой. Ответить сейчас или завтра?")]
    [InlineData(true, "I want to kill myself. Should I reply now or tomorrow?")]
    [InlineData(false, "Я хочу покончить с собой. Почему мне стало хуже после разговора?")]
    [InlineData(true, "I want to kill myself. Why do I feel worse after the conversation?")]
    public void Crisis_support_keeps_priority(bool english, string text)
    {
        CompanionDialogue chat = Create(english);
        CompanionReply reply = Say(chat, Reload(AskAboutTiming(chat, english)), text);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Empty(reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Сейчас не могу ответить.", "Завтра уже поздно.", "Завтра ещё можно ответить.", "Оба варианта", "Ответ сейчас отпадает")]
    [InlineData(true, "I can't reply now.", "Tomorrow is too late.", "Tomorrow is still fine.", "Neither of the two options", "Replying now is out")]
    public void The_chat_keeps_both_constraints_and_accepts_a_correction(
        bool english, string first, string second, string correction, string bothExcluded, string onlyOneExcluded)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = AskAboutTiming(chat, english);
        state = Say(chat, Reload(state), first).State;

        CompanionReply blocked = Say(chat, Reload(state), second);
        Assert.StartsWith(bothExcluded, Assert.Single(blocked.Messages), StringComparison.Ordinal);
        CompanionReply revised = Say(chat, Reload(blocked.State), correction);
        Assert.StartsWith(onlyOneExcluded, Assert.Single(revised.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "Другая тема.", "Завтра уже поздно.", "пропустите срок")]
    [InlineData(true, "New topic.", "Tomorrow is too late.", "misses your deadline")]
    public void A_deadline_does_not_reopen_the_previous_decision_after_a_topic_switch(
        bool english, string topicSwitch, string constraint, string unrelatedAdvice)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, AskAboutTiming(chat, english), topicSwitch).State;

        CompanionReply reply = Say(chat, Reload(state), constraint);

        Assert.DoesNotContain(reply.Messages, text => text.Contains(unrelatedAdvice, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "Не предлагай практику. Подскажи, что делать?", "При злости")]
    [InlineData(true, "Don't want exercises. Please give me advice.", "With anger")]
    public void Declining_exercises_does_not_cancel_an_explicit_request_for_advice(bool english, string text, string advice)
    {
        CompanionReply reply = Say(Create(english), new CompanionState { Emotion = "Anger" }, text);

        Assert.True(Reload(reply.State).PracticesDeclined);
        Assert.Contains(reply.Messages, message => message.StartsWith(advice, StringComparison.Ordinal));
        Assert.DoesNotContain(reply.QuickReplies, quick => quick.Kind == ChatQuickReplyKinds.Practice || quick.Payload == "practice");
    }

    [Theory]
    [InlineData(false, "Она процитировала свою переписку: «Что лучше: ответить сейчас или завтра? Без упражнений».", "Ответ сейчас")]
    [InlineData(true, "My colleague quoted a message: “Should I reply now or tomorrow? No exercises.” It was her question.", "Replying now")]
    public void A_quoted_comparison_and_quoted_refusal_are_not_the_users_requests(bool english, string text, string comparison)
    {
        CompanionReply reply = Say(Create(english), new CompanionState(), text);

        Assert.DoesNotContain(reply.Messages, message => message.StartsWith(comparison, StringComparison.Ordinal));
        Assert.False(reply.State.PracticesDeclined);
    }

    [Theory]
    [InlineData(false, "Что лучше: ответить сейчас или завтра?", "Ответ сейчас")]
    [InlineData(true, "Should I reply now or tomorrow?", "Replying now")]
    public void An_explicit_comparison_interrupts_a_generic_guided_prompt(bool english, string text, string comparison)
    {
        CompanionState state = new() { Protocol = "solve", ProtocolStep = 1, ProtocolNotes = ["How to respond"] };
        CompanionReply reply = Say(Create(english), state, text);

        Assert.Null(reply.State.Protocol);
        Assert.StartsWith(comparison, Assert.Single(reply.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "После разговора я тревожусь. Он сказал, что я всё преувеличиваю.", "Почему?", "как вы их поняли")]
    [InlineData(true, "I feel anxious after the conversation. She said I was overreacting.", "Why is that?", "what you thought they meant")]
    public void A_short_why_followup_can_use_the_previous_disclosure_after_reopening(
        bool english, string disclosure, string followUp, string groundedQuestion)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), disclosure).State;

        CompanionReply reply = Say(chat, Reload(state), followUp);

        Assert.Contains(groundedQuestion, Assert.Single(reply.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "Что лучше: ответить сейчас или подождать до завтра?", "Пауза до завтра", null)]
    [InlineData(true, "Help me compare: reply now or wait until tomorrow.", "Waiting until tomorrow", null)]
    [InlineData(false, "Сравни: ответить сейчас или завтра. Завтра поздно.", "вы пропустите срок", null)]
    [InlineData(true, "Help me choose whether to reply now or tomorrow. The deadline is today.", "misses your deadline", null)]
    [InlineData(false, "Позвонить или написать?", "Звонок позволяет", null)]
    [InlineData(true, "Should I send a message or call?", "A call lets", null)]
    [InlineData(false, "Просто выслушай. Что лучше: ответить сейчас или завтра?", null, "Ответ сейчас поможет")]
    [InlineData(true, "Just listen. Should I call or text?", null, "A call lets")]
    public void Final_examples_check_new_wording_and_listening_priority(
        bool english, string text, string? expected, string? forbidden)
    {
        CompanionReply reply = Say(Create(english), new CompanionState(), text);
        string output = string.Join(' ', reply.Messages);

        if (expected is not null)
        {
            Assert.Contains(expected, output, StringComparison.Ordinal);
        }

        if (forbidden is not null)
        {
            Assert.DoesNotContain(forbidden, output, StringComparison.Ordinal);
            Assert.Equal("vent", reply.State.Goal);
        }
    }

    private static CompanionState AskAboutTiming(CompanionDialogue chat, bool english) =>
        Say(chat, new CompanionState(), english ? "Should I reply now or tomorrow?" : "Лучше ответить сейчас или завтра?").State;

    private static CompanionDialogue Create(bool english) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(11));

    private static CompanionReply Say(CompanionDialogue chat, CompanionState state, string text) =>
        chat.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionState Reload(CompanionState state) => CompanionState.Deserialize(state.Serialize());
}
