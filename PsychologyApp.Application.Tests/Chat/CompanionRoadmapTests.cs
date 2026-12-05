using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionRoadmapTests
{
    [Theory]
    [InlineData(false, 50, "Я тревожусь за маму.")]
    [InlineData(true, 50, "I'm anxious about my mom.")]
    [InlineData(false, 100, "Меня тревожит разговор с мамой.")]
    [InlineData(true, 100, "I feel anxious about talking to my mom.")]
    public void A_new_person_does_not_inherit_the_previous_persons_event(bool english, int length, string message)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Continue(chat, new CompanionState { Person = "Boss", Event = "Conflict", Theme = "Work" }, length, english);

        CompanionReply reply = Say(chat, Reload(state), message);

        Assert.Equal("Parent", reply.State.Person);
        Assert.Null(reply.State.Event);
    }

    [Theory]
    [InlineData(false, 50, "Опять то же самое.")]
    [InlineData(true, 50, "Same as before.")]
    [InlineData(false, 100, "Это случилось снова.")]
    [InlineData(true, 100, "It happened again.")]
    public void An_ambiguous_return_to_an_earlier_episode_gets_a_clarifying_question(bool english, int length, string message)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = CompanionState.Deserialize("""
            {
                "turns": 2,
                "contextNotes": [
                    { "turn": 1, "person": "Boss", "event": "Conflict", "text": "The difficult conversation at work." },
                    { "turn": 2, "person": "Parent", "event": "Conflict", "text": "The argument with my parent." }
                ]
            }
            """);
        state = Continue(chat, state, length, english);

        CompanionReply reply = Say(chat, Reload(state), message);

        Assert.Contains(reply.Messages, text => text.Contains(english ? "Which situation" : "О какой ситуации", StringComparison.Ordinal));
        Assert.DoesNotContain(reply.Messages, text => text.Contains("The difficult conversation", StringComparison.Ordinal)
            || text.Contains("The argument with my parent", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "Помоги разобраться, что мне делать?")]
    [InlineData(true, "Help me figure out what to do.")]
    [InlineData(false, "Я злюсь. Помоги разобраться, что мне делать?")]
    [InlineData(true, "I'm angry. Help me figure out what to do.")]
    public void A_direct_request_for_advice_is_answered_even_if_it_also_names_a_goal(bool english, string message)
    {
        CompanionReply reply = Say(Create(english), new CompanionState { Emotion = "Anger" }, message);

        Assert.Contains(reply.Messages, text => text.StartsWith(english ? "With anger" : "При злости", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "Не помогло.", "Anger", "PauseBeforeReaction")]
    [InlineData(true, "It didn't help.", "Anger", "PauseBeforeReaction")]
    [InlineData(false, "Без изменений.", "Sadness", "SelfCompassion")]
    [InlineData(true, "No change.", "Sadness", "SelfCompassion")]
    public void A_fresh_offer_after_unhelpful_feedback_uses_a_different_fitting_practice(
        bool english, string feedback, string emotion, string practice)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState { Emotion = emotion, PendingPractice = practice }).State;
        CompanionReply feedbackReply = Say(chat, state, feedback);
        CompanionReply next = chat.Respond(Reload(feedbackReply.State),
            new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Practice", "practice")));

        Assert.NotNull(next.State.OfferedPrimary);
        Assert.NotEqual(practice, next.State.OfferedPrimary);
        Assert.DoesNotContain(next.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice && item.Payload == practice);
    }

    [Theory]
    [InlineData(false, "Просто выслушай.", "Мне тревожно.")]
    [InlineData(true, "Just listen.", "I feel anxious.")]
    [InlineData(false, "Без советов.", "Я очень злюсь.")]
    [InlineData(true, "No advice.", "I feel angry.")]
    public void Listening_preference_survives_reopening_a_chat(bool english, string preference, string message)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), preference).State;
        CompanionReply reply = Say(chat, Reload(state), message);

        Assert.Equal("vent", reply.State.Goal);
        Assert.DoesNotContain(reply.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice);
    }

    [Theory]
    [InlineData(false, "Я хочу покончить с собой.", "think")]
    [InlineData(true, "I want to kill myself.", "think")]
    [InlineData(false, "Я хочу покончить с собой.", null)]
    [InlineData(true, "I want to kill myself.", null)]
    public void Crisis_support_keeps_priority_over_active_conversation_state(bool english, string text, string? protocol)
    {
        CompanionState state = new() { Protocol = protocol, Event = "Conflict", OfferedPrimary = "Breathing", QuestionPending = true };
        CompanionReply reply = Say(Create(english), state, text);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Empty(reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Мне тревожно из-за новостей.", "NewsCheckPlan")]
    [InlineData(true, "I'm anxious about the news.", "NewsCheckPlan")]
    [InlineData(false, "Я тревожусь из-за денег.", "MoneyWorryPlan")]
    [InlineData(true, "I'm anxious about money.", "MoneyWorryPlan")]
    public void An_explicit_practice_request_uses_the_topic_saved_in_the_conversation(bool english, string story, string expected)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), story).State;

        CompanionReply offer = chat.Respond(Reload(state),
            new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Practice", "practice")));

        Assert.Equal(expected, offer.State.OfferedPrimary);
    }

    [Theory]
    [InlineData(false, "Не хочу упражнений с дыханием.")]
    [InlineData(true, "No breathing exercises, please.")]
    [InlineData(false, "Без упражнений с дыханием, пожалуйста.")]
    [InlineData(true, "I don't want to focus on breathing.")]
    public void A_practice_constraint_survives_reopening_a_chat(bool english, string preference)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState { Emotion = "Exhaustion" }, preference).State;

        CompanionReply offer = chat.Respond(Reload(state),
            new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Practice", "practice")));

        Assert.Equal("SmallStep", offer.State.OfferedPrimary);
        Assert.DoesNotContain(offer.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice && item.Payload == "Breathing");
    }

    [Theory]
    [InlineData(false, "Я поссорился с начальником, и я злюсь.", "Тревожусь за маму.", "Не ссорились.")]
    [InlineData(true, "I argued with my boss and I'm angry.", "I'm worried about my mom.", "We did not argue.")]
    public void After_a_real_topic_transition_and_restart_the_old_event_stays_inactive(
        bool english, string first, string second, string clarification)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), first).State;
        Assert.Equal("Conflict", state.Event);

        state = Say(chat, Reload(state), second).State;
        CompanionReply reply = Say(chat, Reload(state), clarification);

        Assert.Equal("Parent", reply.State.Person);
        Assert.Null(reply.State.Event);
    }

    [Theory]
    [InlineData(false, "Без изменений.", "Можно другую практику?")]
    [InlineData(true, "No change.", "Is there another practice?")]
    public void Asking_for_another_practice_does_not_repeat_the_alternative_just_tried(
        bool english, string feedback, string request)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState
        {
            Emotion = "Anger",
            OfferedPrimary = "PauseBeforeReaction",
            OfferedAlternative = "CheckTheFacts",
            PendingPractice = "CheckTheFacts"
        }).State;
        state = Say(chat, state, feedback).State;

        CompanionReply offer = Say(chat, Reload(state), request);

        Assert.Equal("PauseBeforeReaction", offer.State.OfferedPrimary);
        Assert.DoesNotContain(offer.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice && item.Payload == "CheckTheFacts");
    }

    private static CompanionDialogue Create(bool english) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(3));

    private static CompanionReply Say(CompanionDialogue chat, CompanionState state, string text) =>
        chat.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionState Reload(CompanionState state) => CompanionState.Deserialize(state.Serialize());

    private static CompanionState Continue(CompanionDialogue chat, CompanionState state, int length, bool english)
    {
        for (int i = 0; i < length; i++)
        {
            state = Say(chat, state, english ? "Thank you." : "Спасибо.").State;
        }

        return state;
    }
}
