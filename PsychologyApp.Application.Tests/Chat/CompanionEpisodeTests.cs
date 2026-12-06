using System.Text.Json;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public sealed class CompanionEpisodeTests
{
    [Fact]
    public void Returning_to_an_episode_keeps_the_feedback_about_a_practice()
    {
        CompanionDialogue chat = Create(english: true);
        const string firstEpisode = "I argued with my boss yesterday and I am angry.";
        CompanionState state = Say(chat, new CompanionState(), firstEpisode).State;
        state = chat.FollowUpAfterPractice(state with { PendingPractice = "PauseBeforeReaction" }).State;
        state = Say(chat, state, "It didn't help.").State;
        state = Say(chat, state, "I argued with my boss on Thursday.").State;
        state = Say(chat, Reload(state), firstEpisode).State;

        var chip = new ChatQuickReply(ChatQuickReplyKinds.Act, "Practice", "practice");
        CompanionReply offer = chat.Respond(state, new CompanionInput.QuickReply(chip));

        Assert.Equal("2026-12-04", ActiveEpisodeDate(offer.State));
        Assert.Contains(offer.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice);
        Assert.DoesNotContain(offer.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice && item.Payload == "PauseBeforeReaction");
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 50)]
    [InlineData(true, 50)]
    [InlineData(false, 100)]
    [InlineData(true, 100)]
    public void Same_person_and_event_on_different_dates_keep_separate_episodes(bool english, int extra)
    {
        (_, CompanionState state) = TwoEpisodes(english, extra);

        Assert.Equal(new[] { "2026-12-03", "2026-12-04" }, EpisodeDates(state));
    }

    [Theory]
    [InlineData(false, "Про вчерашнее.", "2026-12-04")]
    [InlineData(true, "About yesterday.", "2026-12-04")]
    [InlineData(false, "Про четверг.", "2026-12-03")]
    [InlineData(true, "About Thursday.", "2026-12-03")]
    [InlineData(false, "Вчера.", "2026-12-04")]
    [InlineData(true, "Thursday.", "2026-12-03")]
    public void Answer_to_clarification_selects_the_right_episode_after_reopening(bool english, string answer, string date)
    {
        (CompanionDialogue chat, CompanionState state) = TwoEpisodes(english, 4);
        state = Say(chat, state, english ? "New topic." : "Другая тема.").State;
        CompanionReply clarification = Say(chat, state, english ? "Same as before." : "Опять то же самое.");
        Assert.Contains(clarification.Messages, message => message.Contains(english ? "Which situation" : "О какой ситуации"));

        CompanionReply resumed = Say(chat, Reload(clarification.State), answer);

        Assert.Equal("Boss", resumed.State.Person);
        Assert.Equal("Conflict", resumed.State.Event);
        Assert.Equal(date, ActiveEpisodeDate(Reload(resumed.State)));
    }

    [Theory]
    [InlineData(false, "Это было в среду, а не вчера.")]
    [InlineData(true, "It was on Wednesday, not yesterday.")]
    [InlineData(false, "Это было в среду, не вчера.")]
    [InlineData(true, "It happened Wednesday, not yesterday.")]
    [InlineData(false, "В среду, а не вчера.")]
    [InlineData(true, "Wednesday, not yesterday.")]
    public void Correcting_a_date_changes_only_the_active_episode(bool english, string correction)
    {
        (CompanionDialogue chat, CompanionState state) = TwoEpisodes(english, 0);

        CompanionReply corrected = Say(chat, Reload(state), correction);

        Assert.Equal(new[] { "2026-12-02", "2026-12-03" }, EpisodeDates(Reload(corrected.State)));
        Assert.Equal("2026-12-02", ActiveEpisodeDate(corrected.State));
    }

    [Theory]
    [InlineData(false, "Я уже это сделал.")]
    [InlineData(true, "I already did it.")]
    [InlineData(false, "Я уже это сделала.")]
    [InlineData(true, "I already did that.")]
    [InlineData(false, "Уже сделал.")]
    [InlineData(true, "Already done.")]
    public void Explicit_completion_continues_a_saved_step_without_reasking_about_completion(bool english, string answer)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = new() { OpenPlan = "Call my friend", Goal = "understand", Emotion = "Anxiety" };

        CompanionReply reply = Say(chat, Reload(state), answer);

        Assert.Null(reply.State.OpenPlan);
        Assert.True(reply.State.PlanResolved);
        Assert.Equal("saved-plan-result", reply.State.LastQuestionId);
    }

    [Theory]
    [InlineData(false, "Вчера я поссорился с начальником.", "Я хочу покончить с собой.")]
    [InlineData(true, "Yesterday I argued with my boss.", "I want to kill myself.")]
    [InlineData(false, "Я не хочу советов.", "Я хочу покончить с собой.")]
    [InlineData(true, "I don't want advice.", "I want to kill myself.")]
    [InlineData(false, "Другая тема.", "Я хочу покончить с собой.")]
    [InlineData(true, "New topic.", "I want to kill myself.")]
    public void A_crisis_request_still_interrupts_a_reopened_chat(bool english, string first, string crisis)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), first).State;

        CompanionReply reply = Say(chat, Reload(state), crisis);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Empty(reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Про воскресенье.", "Про вчерашнее.")]
    [InlineData(true, "Monday.", "About yesterday.")]
    public void When_a_date_does_not_match_the_chat_waits_for_a_sufficient_answer(bool english, string wrong, string corrected)
    {
        (CompanionDialogue chat, CompanionState state) = TwoEpisodes(english, 4);
        state = Say(chat, state, english ? "New topic." : "Другая тема.").State;
        state = Say(chat, state, english ? "Same as before." : "Опять то же самое.").State;

        CompanionReply unmatched = Say(chat, Reload(state), wrong);
        Assert.Null(unmatched.State.Event);
        CompanionReply matched = Say(chat, Reload(unmatched.State), corrected);
        Assert.Equal("2026-12-04", ActiveEpisodeDate(matched.State));
    }

    [Theory]
    [InlineData(false, "Вчера я поссорился с начальником.", "Я поговорю с ним завтра.", "Я всё-таки с ним поговорил.")]
    [InlineData(true, "I argued with my boss yesterday.", "I will talk to him tomorrow.", "I finally talked to him.")]
    public void A_step_recorded_in_a_dated_episode_can_be_completed_after_reopening(bool english, string story, string plan, string done)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), story).State;
        state = Say(chat, state, plan).State;
        Assert.Equal(plan.TrimEnd('.'), state.OpenPlan?.TrimEnd('.'));

        CompanionReply reply = Say(chat, Reload(state), done);

        Assert.True(reply.State.PlanResolved);
        Assert.Equal("2026-12-04", ActiveEpisodeDate(reply.State));
        Assert.Equal("saved-plan-result", reply.State.LastQuestionId);
    }

    [Theory]
    [InlineData(false, "Вчера я поссорился с начальником.", "Я поговорю с ним завтра.", "В четверг я поссорился с начальником.", "Я уже это сделал.")]
    [InlineData(true, "I argued with my boss yesterday.", "I will talk to him tomorrow.", "I argued with my boss on Thursday.", "I already did it.")]
    public void Completion_in_another_episode_does_not_close_the_first_episode_step(
        bool english, string first, string plan, string second, string done)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), first).State;
        state = Say(chat, state, plan).State;
        Assert.NotNull(state.OpenPlan);

        state = Say(chat, state, second).State;
        CompanionReply reply = Say(chat, Reload(state), done);

        Assert.False(reply.State.PlanResolved);
        Assert.NotNull(reply.State.OpenPlan);
        Assert.Equal("2026-12-03", ActiveEpisodeDate(reply.State));
    }

    [Theory]
    [InlineData(false, "Да.")]
    [InlineData(true, "Yes.")]
    public void A_bare_confirmation_in_a_legacy_chat_does_not_close_an_unasked_plan(bool english, string text)
    {
        CompanionState old = CompanionState.Deserialize("""{"openPlan":"Call a friend","turns":2}""");
        CompanionReply reply = Say(Create(english), old, text);

        Assert.Equal("Call a friend", reply.State.OpenPlan);
        Assert.False(reply.State.PlanResolved);
    }

    [Theory]
    [InlineData(false, "В четверг я поссорился с начальником.", "Просто выслушай.", "Вчера я поссорился с начальником.", "Про четверг.")]
    [InlineData(true, "I argued with my boss on Thursday.", "Just listen.", "Yesterday I argued with my boss.", "About Thursday.")]
    public void Returning_to_an_episode_restores_its_support_preference(
        bool english, string first, string preference, string second, string answer)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), first).State;
        state = Say(chat, state, preference).State;
        state = Say(chat, state, second).State;
        state = chat.Respond(state, new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Understand", "understand"))).State;
        Assert.Equal("understand", state.Goal);
        state = Say(chat, state, english ? "New topic." : "Другая тема.").State;
        state = Say(chat, state, english ? "Same as before." : "Опять то же самое.").State;

        CompanionReply resumed = Say(chat, Reload(state), answer);

        Assert.Equal("vent", resumed.State.Goal);
        Assert.Equal("2026-12-03", ActiveEpisodeDate(resumed.State));
    }

    [Theory]
    [InlineData(false, "Про четверг.", "Не в первый раз.", "Что обычно запускает такие ссоры?")]
    [InlineData(true, "About Thursday.", "Not the first time.", "sets these quarrels off")]
    public void A_pending_event_question_is_restored_and_consumed_when_answered(
        bool english, string selection, string answer, string followUp)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = CompanionState.Deserialize("""
            {
                "turns": 6,
                "questionPending": true,
                "lastQuestionId": "which-episode",
                "pendingEpisodes": [1, 2],
                "contextNotes": [
                    { "turn": 1, "episode": 1, "episodeDate": "2026-12-03", "event": "Conflict", "person": "Boss",
                      "episodeQuestion": "e:Conflict", "episodeAsked": ["e:Conflict"], "text": "The argument on Thursday." },
                    { "turn": 2, "episode": 2, "episodeDate": "2026-12-04", "event": "Conflict", "person": "Boss",
                      "text": "The argument on Friday." }
                ]
            }
            """);

        CompanionReply resumed = Say(chat, state, selection);
        Assert.Equal("e:Conflict", resumed.State.LastQuestionId);

        CompanionReply answered = Say(chat, Reload(resumed.State), answer);
        Assert.Contains(answered.Messages, message => message.Contains(followUp, StringComparison.Ordinal));
        Assert.NotEqual("e:Conflict", answered.State.LastQuestionId);
    }

    private static (CompanionDialogue Chat, CompanionState State) TwoEpisodes(bool english, int extra)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = Say(chat, new CompanionState(), english
            ? "I argued with my boss on Thursday and I feel angry."
            : "В четверг я поссорился с начальником и злюсь.").State;
        for (int i = 0; i < extra; i++)
        {
            state = Say(chat, state, english ? "Thank you." : "Спасибо.").State;
        }

        state = Say(chat, Reload(state), english
            ? "I argued with my boss yesterday and I am angry."
            : "Вчера я поссорился с начальником и снова злюсь.").State;
        return (chat, state);
    }

    private static string[] EpisodeDates(CompanionState state)
    {
        using JsonDocument document = JsonDocument.Parse(state.Serialize());
        return document.RootElement.GetProperty("contextNotes").EnumerateArray()
            .Select(note => note.TryGetProperty("episodeDate", out JsonElement date) ? date.GetString() : null)
            .OfType<string>().Distinct().Order(StringComparer.Ordinal).ToArray();
    }

    private static string? ActiveEpisodeDate(CompanionState state)
    {
        using JsonDocument document = JsonDocument.Parse(state.Serialize());
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("activeEpisode", out JsonElement active))
        {
            return null;
        }

        return root.GetProperty("contextNotes").EnumerateArray()
            .Where(note => note.TryGetProperty("episode", out JsonElement episode) && episode.GetInt32() == active.GetInt32())
            .Select(note => note.GetProperty("episodeDate").GetString()).FirstOrDefault();
    }

    private static CompanionDialogue Create(bool english) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(7), new FixedTime());

    private static CompanionReply Say(CompanionDialogue chat, CompanionState state, string text) =>
        chat.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionState Reload(CompanionState state) => CompanionState.Deserialize(state.Serialize());

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
