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

    public static IEnumerable<object[]> FeedbackScenarios()
    {
        string[] ru = ["Легче", "Мне стало легче!", "Помогло", "Стало немного лучше", "Без изменений",
            "Не стало легче", "Не помогло", "Мне не помогло", "Хуже", "Мне стало хуже", "Стало ещё хуже", "Мне тяжелее"];
        string[] en = ["Better", "I feel better!", "It helped", "A little better", "No change",
            "Not better", "It didn't help", "It did not help me", "Worse", "I feel worse", "Even worse", "Much worse"];
        foreach (bool english in new[] { false, true })
        foreach (string practice in new[] { "Grounding", "Breathing", "CheckTheFacts", "SelfCompassion", "SmallStep" })
        foreach (bool rated in new[] { false, true })
        for (int i = 0; i < ru.Length; i++)
        {
            yield return [english, practice, rated, english ? en[i] : ru[i], 1 - i / 4];
        }
    }

    [Theory]
    [MemberData(nameof(FeedbackScenarios))]
    public void Feedback_is_understood_once_even_after_reopening(bool english, string practice, bool rated, string words, int change)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState { PendingPractice = practice }).State;
        if (rated)
        {
            state = Say(chat, state, "5").State;
        }

        CompanionReply reply = Say(chat, Reload(state), words);
        Assert.False(reply.State.AwaitingPostPracticeRating);
        Assert.Contains((change, english) switch
        {
            (1, true) => "easier", (1, false) => "легче",
            (0, true) => "same", (0, false) => "без изменений",
            (_, true) => "harder", _ => "тяжелее"
        }, Assert.Single(reply.Messages));
        Assert.Equal(change > 0 ? 1 : 0, reply.State.HelpedPractices.Count);
        Assert.Equal(reply.State.HelpedPractices.Count, Say(chat, Reload(reply.State), words).State.HelpedPractices.Count);
    }

    [Theory]
    [InlineData(false, "Мне стало легче, спасибо", "Можно другую практику?")]
    [InlineData(true, "I feel better, thanks", "Is there another practice?")]
    public void Acknowledging_progress_can_end_without_another_question(bool english, string words, string request)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState { PendingPractice = "Grounding" }).State;
        CompanionReply reply = Say(chat, Reload(state), words);
        Assert.Contains("Grounding", reply.State.HelpedPractices);
        Assert.False(reply.State.QuestionPending);
        Assert.Empty(reply.QuickReplies);
        Assert.NotEmpty(Say(chat, reply.State, request).Messages);
    }

    [Theory]
    [InlineData(false, "Я всегда всё порчу", "В прошлый раз получилось", "Иногда я ошибаюсь", "Какой был мой вывод?")]
    [InlineData(true, "I always fail", "Last time I succeeded", "Sometimes I make mistakes", "What was my conclusion?")]
    public void A_checked_thought_uses_the_exception_and_is_recallable(bool english, string thought, string exception, string conclusion, string recall)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = new() { Protocol = "think" };
        foreach (string answer in new[] { thought, "8", english ? "One mistake" : "Одна ошибка", exception, english ? "It happens" : "Бывает" })
        {
            state = Say(chat, Reload(state), answer).State;
        }

        Assert.Contains(exception, state.LastQuestion);
        state = Say(chat, Reload(state), conclusion).State;
        CompanionReply summary = Say(chat, state, "3");
        Assert.Contains(exception, Assert.Single(summary.Messages));
        CompanionState reopened = Reload(Continue(chat, summary.State, 100, english));
        Assert.Contains(conclusion, Assert.Single(Say(chat, reopened, recall).Messages));
        CompanionState changed = Say(chat, reopened, english ? "Let's change the subject" : "Давай сменим тему").State;
        Assert.DoesNotContain(Say(chat, changed, recall).Messages, m => m.Contains(conclusion, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "Завтра уточню срок у коллеги", "стоп")]
    [InlineData(true, "Tomorrow I will check the deadline", "stop")]
    public void The_person_can_choose_or_cancel_a_next_step(bool english, string plan, string stop)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = new()
        {
            Protocol = "think", ProtocolStep = 6, ProtocolBelief = 8,
            ProtocolNotes = ["A", "B", "C", "D", "E"]
        };
        CompanionReply summary = Say(chat, Reload(state), "4");
        Assert.Null(summary.State.NewPlan);
        ChatQuickReply chip = Assert.Single(summary.QuickReplies, c => c.Payload == "protocol:next-step");
        CompanionReply prompt = chat.Respond(Reload(summary.State), new CompanionInput.QuickReply(chip));
        Assert.Null(Say(chat, Reload(prompt.State), stop).State.NewPlan);
        CompanionReply result = Say(chat, Reload(prompt.State), plan);
        Assert.Equal(plan, Reload(result.State).NewPlan);
        Assert.Null(result.State.Protocol);
        Assert.False(result.State.QuestionPending);
    }

    [Fact]
    public void Chat_practice_only_offers_the_current_situation()
    {
        CompanionDialogue chat = Create(true);
        CompanionState state = chat.Respond(new CompanionState(),
            new CompanionInput.ThoughtRecord("A missed call", "They may be busy", null, null)).State;
        Assert.Equal("A missed call", Reload(state).PracticeSituation);
        Assert.Null((state with { TraumaAcknowledged = true }).PracticeSituation);
        Assert.Null((state with { GriefShared = true }).PracticeSituation);
        Assert.Null(Say(chat, Reload(state), "Let's change the subject").State.PracticeSituation);
    }

    [Fact]
    public void Unrelated_preference_cannot_replace_a_suitable_offer()
    {
        CompanionState state = new() { Emotion = "Anger", PreferredPractice = "MoneyWorryPlan" };
        CompanionReply offer = Create(true).Respond(state,
            new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Practice", "practice")));
        Assert.Equal("PauseBeforeReaction", offer.State.OfferedPrimary);
        Assert.DoesNotContain(offer.QuickReplies, c => c.Payload == "MoneyWorryPlan");
    }

    [Theory]
    [InlineData(true, "I am afraid that I will lose my job")]
    [InlineData(false, "Я боюсь, что потеряю работу")]
    public void Do_not_ask_for_a_feared_outcome_already_named(bool english, string message)
    {
        CompanionState state = new() { Emotion = "Anxiety", AskedQuestions = ["trigger"], GoalAsked = true };
        CompanionReply reply = Say(Create(english), state, message);
        Assert.Contains("worst_case", reply.State.AskedQuestions);
        Assert.NotEqual("worst_case", reply.State.LastQuestionId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_body_questions_when_the_person_has_opted_out(bool english)
    {
        CompanionState state = new()
        {
            Emotion = "Anxiety", AvoidsBodyFocus = true, AskedQuestions = ["trigger", "worst_case"]
        };
        CompanionReply reply = Create(english).Respond(Reload(state),
            new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Understand", "goal:understand")));
        Assert.Equal("need", reply.State.LastQuestionId);
    }

    [Theory]
    [InlineData("Мне стало лучше, но потом опять хуже")]
    [InlineData("It helped my friend, not me")]
    public void Mixed_feedback_does_not_count_as_success(string message)
    {
        CompanionDialogue chat = Create(message.StartsWith("It", StringComparison.Ordinal));
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState { PendingPractice = "Grounding" }).State;
        Assert.Empty(Say(chat, state, message).State.HelpedPractices);
    }

    [Theory]
    [InlineData(null, "May be busy")]
    [InlineData("Was travelling", "Was travelling")]
    public void Recall_uses_the_latest_explicit_journal_conclusion(string? later, string expected)
    {
        CompanionDialogue chat = Create(true);
        CompanionState state = chat.Respond(new CompanionState(),
            new CompanionInput.ThoughtRecord("A missed call", "May be busy", null, later)).State;
        CompanionReply recall = Say(chat, Reload(state), "What was my conclusion?");
        Assert.Contains(expected, Assert.Single(recall.Messages));
        Assert.False(recall.State.QuestionPending);
    }

    [Theory]
    [InlineData(false, "Хочу проверить прогноз", "Я хочу покончить с собой")]
    [InlineData(true, "Test a prediction", "I want to kill myself")]
    public void Crisis_interrupts_a_prediction_without_saving_a_step(bool english, string start, string message)
    {
        CompanionDialogue chat = Create(english);
        CompanionState active = Say(chat, new CompanionState(), start).State;
        Assert.Equal("experiment", active.Protocol);
        CompanionReply reply = Say(chat, Reload(active), message);
        Assert.Null(reply.State.Protocol);
        Assert.Null(reply.State.NewPlan);
        Assert.DoesNotContain(reply.QuickReplies, c => c.Kind != ChatQuickReplyKinds.CrisisHelp);
    }

    [Theory]
    [InlineData(true, "Remind me of my plan", "Send a draft", "They will reject it")]
    [InlineData(false, "Напомни мой план", "Отправить черновик", "Его отклонят")]
    public void Recalled_plan_can_be_reviewed_after_reopening(bool english, string request, string step, string prediction)
    {
        CompanionDialogue chat = Create(english);
        CompanionState state = PlanExperiment(chat, english, prediction, step);
        CompanionReply recall = Say(chat, Reload(state), request);
        string prompt = Assert.Single(recall.Messages);
        Assert.Contains(step, prompt);
        Assert.Contains(prediction, prompt);
        Assert.Contains("8/10", prompt);
        ChatQuickReply done = Assert.Single(recall.QuickReplies, c => c.Payload == "plan:done");
        CompanionReply review = chat.Respond(Reload(recall.State), new CompanionInput.QuickReply(done));
        Assert.Contains(prediction, Assert.Single(review.Messages));
        CompanionReply observation = Say(chat, Reload(review.State), english ? "They accepted it" : "Его приняли");
        CompanionReply summary = Say(chat, Reload(observation.State), "2");
        Assert.Contains("8/10 → 2/10", Assert.Single(summary.Messages));
    }

    [Fact]
    public void Asking_to_test_an_open_prediction_resumes_it_instead_of_starting_over()
    {
        var chat = Create(true);
        CompanionState state = PlanExperiment(chat, true, "No answer", "Call tomorrow");
        CompanionReply reply = Say(chat, state, "Test a prediction");
        Assert.Contains(reply.QuickReplies, choice => choice.Payload == "plan:partly");
        Assert.Contains("No answer", Assert.Single(reply.Messages));
    }

    [Theory]
    [InlineData(true, "They always ignore me", "always")]
    [InlineData(false, "У меня никогда не получится", "никогда")]
    public void Absolute_thoughts_prompt_for_a_specific_example(bool english, string thought, string word)
    {
        var chat = Create(english);
        var start = chat.Respond(new(), new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Act, "Think", "protocol:think")));
        var belief = Say(chat, start.State, thought);
        var question = Say(chat, Reload(belief.State), "7");
        Assert.Contains(word, Assert.Single(question.Messages), StringComparison.OrdinalIgnoreCase);
    }

    private static CompanionState PlanExperiment(CompanionDialogue chat, bool english, string prediction, string step)
    {
        var start = Say(chat, new(), english ? "Test a prediction" : "Хочу проверить прогноз");
        var forecast = Say(chat, start.State, prediction);
        var confidence = Say(chat, forecast.State, "8");
        var saved = Say(chat, confidence.State, step);
        Assert.Equal(step, saved.State.NewPlan);
        return saved.State with { OpenPlan = step, NewPlan = null };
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
