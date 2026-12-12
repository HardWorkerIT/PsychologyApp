using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

public class CompanionDialogueTests
{
    private sealed class FixedTime(DateTime utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utc, TimeSpan.Zero);
    }

    private static readonly DateTime Now = new(2026, 9, 21, 12, 0, 0, DateTimeKind.Utc);

    private static CompanionDialogue Create(bool english = false) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(3), new FixedTime(Now));

    private static CompanionReply Say(CompanionDialogue d, CompanionState state, string text) =>
        d.Respond(state, new CompanionInput.FreeText(text));

    private static CompanionReply Tap(CompanionDialogue d, CompanionState state, string kind, string label, string? payload = null) =>
        d.Respond(state, new CompanionInput.QuickReply(new ChatQuickReply(kind, label, payload)));

    [Fact]
    public void RefusingExercisesAndEndingTheConversationTakePriorityOverPanic()
    {
        CompanionDialogue chat = Create();
        CompanionReply refusal = Say(chat, new(), "Мне тревожно и сердце колотится. Не предлагай упражнения");
        CompanionReply stop = Say(chat, refusal.State, "Я не хочу продолжать");

        Assert.Null(refusal.State.OfferedPrimary);
        Assert.Null(stop.State.OfferedPrimary);
        Assert.DoesNotContain(refusal.QuickReplies.Concat(stop.QuickReplies), reply => reply.Kind == ChatQuickReplyKinds.Practice);
    }

    [Theory]
    [InlineData(false, "Я в порядке, но друг написал: «Я хочу умереть». Что ему сказать?", "как помочь человеку")]
    [InlineData(true, "My friend texted me: \"I want to kill myself\". How can I support her?", "helping them")]
    public void AQuotedCrisisKeepsUrgentHelpAndAddressesThePersonAskingForSomeoneElse(bool english, string text, string expected)
    {
        CompanionReply reply = Say(Create(english), new(), text);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Contains(expected, Assert.Single(reply.Messages));
        Assert.Empty(reply.State.RecentTexts);
    }

    [Fact]
    public void APartnersJobLossDoesNotReplaceTheUsersOwnNews()
    {
        CompanionReply reply = Say(Create(), new(), "Уволили мужа, а я рада, что меня повысили");

        Assert.NotEqual("JobLoss", reply.State.Event);
        Assert.NotEqual("Partner", reply.State.Person);
        Assert.NotEqual(CompanionEmotion.Anxiety, reply.Emotion);
    }

    [Fact]
    public void AnExplicitNewTopicDoesNotInheritThePreviousPerson()
    {
        CompanionDialogue chat = Create();
        CompanionReply before = Say(chat, new(), "Мне тревожно из-за ссоры с мамой");
        CompanionReply after = Say(chat, before.State, "А теперь хочу поговорить о том, что завтра собеседование");

        Assert.Equal("Work", after.State.Theme);
        Assert.Null(after.State.Person);
        Assert.DoesNotContain(after.State.RecentTexts, message => message.Contains("мамой"));
    }

    [Theory]
    [InlineData("Ответить сейчас или завтра?", "Спасибо", "Срок сегодня, до 18:00", "завтра")]
    [InlineData("Позвонить или написать?", "Хм", "Позвонить не могу", "отпадает")]
    public void PracticalConstraintsStillReachTheOpenDecisionAfterAShortAside(string choice, string aside, string constraint, string expected)
    {
        CompanionDialogue chat = Create();
        CompanionReply before = Say(chat, new(), choice);
        CompanionReply pause = Say(chat, before.State, aside);
        CompanionReply revised = Say(chat, CompanionState.Deserialize(pause.State.Serialize()), constraint);

        Assert.Contains(expected, Assert.Single(revised.Messages), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ShortWhyAfterATensionQuestionAsksWhatThePersonMeans()
    {
        CompanionDialogue chat = Create();
        CompanionReply first = Say(chat, new(), "У меня было всё спокойно, пока сестра не позвонила");
        CompanionReply next = Say(chat, first.State, "Я не тревожусь, мне обидно");
        Assert.Contains(next.Messages, message => message.Contains("от 0 до 10"));

        CompanionReply reply = Say(chat, next.State, "А почему?");

        Assert.Contains("зачем я предложил оценку", Assert.Single(reply.Messages));
        Assert.Empty(reply.QuickReplies);

        CompanionReply explained = Say(chat, CompanionState.Deserialize(reply.State.Serialize()), "Зачем нужна оценка?");
        Assert.Contains(explained.QuickReplies, chip => chip.Kind == ChatQuickReplyKinds.Rating);
        Assert.Equal(6, Say(chat, explained.State, "6").State.LastIntensity);
    }

    [Fact]
    public void ImportedThoughtRecordConclusionCanBeRecalledAfterRecentMessagesRollOver()
    {
        CompanionDialogue chat = Create(english: true);
        var saved = new CompanionInput.ThoughtRecord("A colleague replied briefly", "I could ask what they meant",
            "They said they were busy", "I no longer read it as criticism");
        CompanionState state = chat.Respond(new(), saved).State;
        foreach (string message in new[] { "It is clearer that they were busy", "That surprised me", "I'm still thinking about it" })
        {
            state = CompanionState.Deserialize(Say(chat, state, message).State.Serialize());
        }

        CompanionReply reply = Say(chat, state, "What did I originally conclude?");

        Assert.Contains(saved.Conclusion, Assert.Single(reply.Messages));

        CompanionReply later = Say(chat, reply.State, "What happened afterwards?");
        Assert.Contains(saved.LaterEvent!, Assert.Single(later.Messages));
        CompanionReply updated = Say(chat, later.State, "What did my conclusion change to?");
        Assert.Contains(saved.LaterConclusion!, Assert.Single(updated.Messages));
        CompanionReply switched = Say(chat, updated.State, "Let's talk about something else. I have an exam tomorrow.");
        Assert.DoesNotContain(saved.Conclusion, string.Join(" ", Say(chat, switched.State, "What did I originally conclude?").Messages));
    }

    [Fact]
    public void ARequestForAdviceAfterASecondSituationAsksWhichSituationToDiscuss()
    {
        CompanionDialogue chat = Create();
        CompanionReply first = Say(chat, new(), "На работе меня уволили");
        CompanionReply next = Say(chat, first.State, "А ещё у меня заболел кот");
        CompanionReply advice = Say(chat, CompanionState.Deserialize(next.State.Serialize()), "Что мне делать?");

        Assert.Contains("предыдущую ситуацию", Assert.Single(advice.Messages));
        Assert.Empty(advice.QuickReplies);
    }

    [Fact]
    public void DiscussingASavedThoughtRecordKeepsBothConclusionsAndAsksAboutWhatChanged()
    {
        var record = new CompanionInput.ThoughtRecord(
            "Коллега резко ответил", "Я решил, что подвёл команду", "Коллега объяснил, что спешил", "Причина могла быть другой");
        CompanionReply reply = Create().Respond(new CompanionState(), record);

        Assert.Contains("первый вывод", Assert.Single(reply.Messages));
        Assert.True(reply.State.QuestionPending);
        Assert.Contains(record.Format(false), reply.State.RecentTexts);
        Assert.Empty(reply.QuickReplies);
    }

    [Fact]
    public void DiscussingASavedThoughtRecordUsesTheCrisisRouteEvenIfOnlyTheFollowUpContainsTheSignal()
    {
        var record = new CompanionInput.ThoughtRecord("A difficult conversation", "I could ask what they meant",
            "I want to kill myself", null);
        CompanionReply reply = Create(english: true).Respond(new CompanionState(), record);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action?.Kind);
        Assert.Empty(reply.State.RecentTexts);
    }

    [Fact]
    public void Does_not_repeat_the_only_eligible_practice_after_the_user_says_it_did_not_help()
    {
        CompanionDialogue chat = Create();
        CompanionState state = chat.FollowUpAfterPractice(new CompanionState
        {
            Emotion = "Panic",
            AvoidsBodyFocus = true,
            PendingPractice = "ExternalOrientation"
        }).State;
        CompanionReply feedback = Say(chat, state, "Не помогло.");

        CompanionReply next = Tap(chat, feedback.State, ChatQuickReplyKinds.Act, "Практика", "practice");

        Assert.Null(next.State.OfferedPrimary);
        Assert.DoesNotContain(next.QuickReplies, item => item.Kind == ChatQuickReplyKinds.Practice);
    }

    [Fact]
    public void Does_not_reflect_another_persons_emotion_as_the_users()
    {
        CompanionReply reply = Say(Create(), new CompanionState(), "Мама тревожится из-за переезда");

        Assert.Equal(CompanionEmotion.Unknown, reply.Emotion);
        Assert.True(reply.State.QuestionPending);
        Assert.DoesNotContain(reply.Messages, message => message.Contains("вам тревожно", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(reply.Messages, message => message.Contains("вы тревожитесь", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_numeric_value_outside_the_practice_catalog_does_not_create_a_navigation_action()
    {
        CompanionReply reply = Tap(Create(), new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Practice, "Start", "999");

        Assert.Null(reply.Action);
        Assert.Null(reply.State.PendingPractice);

        CompanionReply invalidEmotion = Tap(Create(), new CompanionState(), ChatQuickReplyKinds.Emotion, "Unknown", "999");
        Assert.Equal(CompanionEmotion.Unknown.ToString(), invalidEmotion.State.Emotion);

        CompanionReply invalidArticle = Tap(Create(), new CompanionState(), ChatQuickReplyKinds.Act, "Read", "article:missing");
        Assert.Null(invalidArticle.Action);
        CompanionReply invalidTest = Tap(Create(), new CompanionState(), ChatQuickReplyKinds.Act, "Take", "test:missing");
        Assert.Null(invalidTest.Action);
    }

    [Fact]
    public void Undefined_numeric_emotions_and_themes_in_restored_state_are_treated_as_unknown()
    {
        CompanionState restored = CompanionState.Deserialize(
            "{\"emotion\":\"999\",\"secondary\":\"999\",\"theme\":\"999\",\"person\":\"999\",\"event\":\"999\",\"pending\":\"999\",\"primary\":\"999\",\"alternative\":\"999\",\"lastPractice\":\"999\",\"preferred\":\"999\",\"helped\":[\"999\",\"Breathing\"]}");

        Assert.Equal(nameof(CompanionEmotion.Unknown), restored.Emotion);
        Assert.Equal(nameof(CompanionEmotion.Unknown), restored.Secondary);
        Assert.Null(restored.Theme);
        Assert.Null(restored.Person);
        Assert.Null(restored.Event);
        Assert.Null(restored.PendingPractice);
        Assert.Null(restored.OfferedPrimary);
        Assert.Null(restored.OfferedAlternative);
        Assert.Null(restored.LastPractice);
        Assert.Null(restored.PreferredPractice);
        Assert.Equal([nameof(TechniqueId.Breathing)], restored.HelpedPractices);
        Assert.Equal(CompanionEmotion.Unknown, Say(Create(), restored, "Привет").Emotion);
    }

    [Fact]
    public void A_long_message_that_names_no_feeling_gets_the_choice_of_feelings_at_once()
    {
        CompanionDialogue dialogue = Create();
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, "Сегодня на работе случилось такое, что я до сих пор не могу прийти в себя после разговора");

        Assert.Equal(CompanionEmotion.Unknown.ToString(), reply.State.Emotion);
        Assert.NotEmpty(reply.QuickReplies);
    }

    [Theory]
    [InlineData("Опять накрыло воспоминание, я будто снова там", false)]
    [InlineData("У меня флешбэк, всё происходит снова", false)]
    [InlineData("I'm having a flashback, it's happening again", true)]
    public void A_flashback_is_met_with_the_way_back_to_the_present_first(string text, bool english)
    {
        // Answering a relived trauma with "it sounds like panic" and breathing misses it; the flashback help names the past as past.
        CompanionDialogue dialogue = Create(english);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, text);

        Assert.Equal(nameof(TechniqueId.Flashback), reply.QuickReplies[0].Payload);
        Assert.Contains(CompanionDialogueContent.FlashbackBridge(english), reply.Messages);
    }

    [Fact]
    public void A_denied_flashback_is_not_treated_as_one()
    {
        SituationAnalysis analysis = new LexiconSituationAnalyzer().Analyze("Это не флешбэк, просто тревожно перед экзаменом");

        Assert.False(analysis.IsFlashback);
    }

    private sealed class StubGuesser(CompanionEmotion? emotion) : IEmotionGuesser
    {
        public EmotionGuess? Guess(string text) => emotion is { } e ? new EmotionGuess(e, 30) : null;
    }

    private static CompanionDialogue CreateWithGuess(CompanionEmotion? guess) =>
        new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english: false, new Random(3), new FixedTime(Now), emotionGuesser: new StubGuesser(guess));

    private const string LongUnrecognised = "Сегодня на работе случилось такое, что я до сих пор не могу прийти в себя после разговора";

    [Fact]
    public void A_guessed_feeling_is_proposed_first_and_named_in_the_question()
    {
        CompanionDialogue dialogue = CreateWithGuess(CompanionEmotion.Anger);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, LongUnrecognised);

        Assert.Equal(CompanionEmotion.Anger.ToString(), reply.QuickReplies[0].Payload);
        Assert.Equal(8, reply.QuickReplies.Count);
        Assert.Contains("злость", reply.Messages[^1]);
        Assert.Equal(CompanionEmotion.Unknown.ToString(), reply.State.Emotion);
    }

    [Fact]
    public void A_guess_without_a_chip_of_its_own_gets_one_in_front()
    {
        CompanionDialogue dialogue = CreateWithGuess(CompanionEmotion.Loneliness);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, LongUnrecognised);

        Assert.Equal(CompanionEmotion.Loneliness.ToString(), reply.QuickReplies[0].Payload);
        Assert.Equal(9, reply.QuickReplies.Count);
    }

    [Fact]
    public void Tapping_the_proposed_chip_confirms_the_feeling()
    {
        CompanionDialogue dialogue = CreateWithGuess(CompanionEmotion.Sadness);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
        CompanionReply proposal = Say(dialogue, state, LongUnrecognised);

        CompanionReply confirmed = Tap(dialogue, proposal.State, ChatQuickReplyKinds.Emotion, proposal.QuickReplies[0].Label, proposal.QuickReplies[0].Payload);

        Assert.Equal(CompanionEmotion.Sadness.ToString(), confirmed.State.Emotion);
    }

    [Fact]
    public void Without_a_guess_the_old_open_choice_is_shown()
    {
        CompanionDialogue dialogue = CreateWithGuess(null);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, LongUnrecognised);

        Assert.Equal(8, reply.QuickReplies.Count);
        Assert.DoesNotContain("Похоже, это", reply.Messages[^1]);
    }

    [Fact]
    public void A_short_message_that_names_no_feeling_does_not_get_the_choice_yet()
    {
        CompanionDialogue dialogue = Create();
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;

        CompanionReply reply = Say(dialogue, state, "Был у врача");

        Assert.Empty(reply.QuickReplies);
    }

    [Fact]
    public void First_chat_greets_in_one_message_without_quick_replies()
    {
        CompanionReply reply = Create().Open(new CompanionState(), previous: null);

        Assert.Single(reply.Messages);
        Assert.Empty(reply.QuickReplies);
    }

    [Fact]
    public void Returning_person_is_reminded_of_the_last_chat_and_asked_how_it_is_now()
    {
        ChatSessionDTO previous = new()
        {
            Id = 1, Title = "Тревога · работа", Emotion = "Anxiety", LastIntensity = 8, MessageCount = 6,
            CreatedAt = Now.AddDays(-3), UpdatedAt = Now.AddDays(-3)
        };

        CompanionReply reply = Create().Open(new CompanionState(), previous);

        Assert.Single(reply.Messages);
        Assert.Contains("«Тревога · работа»", reply.Messages[0]);
        Assert.Contains("3 дня назад", reply.Messages[0]);
        Assert.Contains("8/10", reply.Messages[0]);
        Assert.Equal(4, reply.QuickReplies.Count);
        Assert.All(reply.QuickReplies, q => Assert.Equal(ChatQuickReplyKinds.CheckIn, q.Kind));
    }

    [Fact]
    public void A_previous_chat_with_no_conversation_is_not_mentioned()
    {
        ChatSessionDTO previous = new() { Id = 1, Title = "Новый чат", Emotion = "Anxiety", MessageCount = 1, UpdatedAt = Now };

        Assert.Single(Create().Open(new CompanionState(), previous).Messages);
    }

    [Fact]
    public void First_message_is_quoted_back_then_one_question_follows()
    {
        CompanionReply reply = Say(Create(), new CompanionState(), "Завтра важная презентация, я очень тревожусь. Не могу нормально спать");

        Assert.Equal(CompanionEmotion.Anxiety, reply.Emotion);
        Assert.Equal(2, reply.Messages.Count);
        Assert.Contains("«", reply.Messages[0]);
        Assert.Contains("тревож", reply.Messages[0], StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("?", reply.Messages[1]);
        Assert.Empty(reply.QuickReplies);
        Assert.Equal(1, reply.State.Turns);
        Assert.Single(reply.State.AskedQuestions);
    }

    [Fact]
    public void A_correction_replaces_the_previous_emotion_in_the_live_conversation()
    {
        CompanionDialogue dialogue = Create();
        CompanionState beforeCorrection = new()
        {
            Emotion = nameof(CompanionEmotion.Anger),
            Theme = nameof(CompanionTheme.Relationships),
            RecentTexts = ["Он опять не ответил на сообщение"]
        };

        CompanionReply corrected = Say(dialogue, beforeCorrection, "Нет, я не злюсь — мне страшно, что он уйдёт");

        Assert.Equal(nameof(CompanionEmotion.Anxiety), corrected.State.Emotion);
        Assert.Equal(nameof(CompanionTheme.Relationships), corrected.State.Theme);
        Assert.False(corrected.State.EmotionExplicitlyCleared);
        Assert.Contains(corrected.Messages, message => message.Contains("тревог", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(corrected.Messages, message => message.Contains("вы злитесь", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Panic_gets_help_for_the_body_first_not_questions()
    {
        CompanionReply reply = Say(Create(), new CompanionState(), "Паническая атака, не могу дышать, сердце колотится");

        Assert.Contains(reply.Messages, m => m.Contains("Заземление 5-4-3-2-1"));
        Assert.Equal(4, reply.QuickReplies.Count);
        Assert.Equal("Grounding", reply.QuickReplies[0].Payload);
        Assert.Contains(reply.QuickReplies, c => c.Payload == "resource:somatic");
        Assert.Equal(ChatQuickReplyKinds.More, reply.QuickReplies[^1].Kind);
    }

    [Fact]
    public void A_physical_sensation_already_named_is_not_asked_about_again()
    {
        CompanionReply reply = Say(Create(), new CompanionState(), "Перед встречей чувствую тяжесть в груди и переживаю");

        Assert.Contains("body", reply.State.AskedQuestions);
        Assert.DoesNotContain(reply.Messages, message => message.Contains("Где в теле", StringComparison.Ordinal));
    }

    [Fact]
    public void Second_message_asks_for_a_tension_rating_with_eleven_chips()
    {
        CompanionDialogue d = Create();
        CompanionState state = Say(d, new CompanionState(), "Меня бесит начальник, так злюсь").State;

        CompanionReply reply = Say(d, state, "Он опять при всех раскритиковал мой отчёт");

        Assert.Equal(11, reply.QuickReplies.Count);
        Assert.All(reply.QuickReplies, q => Assert.Equal(ChatQuickReplyKinds.Rating, q.Kind));
        Assert.Contains("от 0 до 10", reply.Messages[^1]);
        Assert.True(reply.State.ScaleAsked);
    }

    [Fact]
    public void High_rating_leads_to_a_calming_practice_and_is_remembered()
    {
        CompanionDialogue d = Create();
        CompanionState state = Say(d, Say(d, new CompanionState(), "Меня бесит начальник").State, "Опять раскритиковал при всех").State;

        CompanionReply reply = Tap(d, state, ChatQuickReplyKinds.Rating, "9", "9");

        Assert.Contains(reply.Messages, m => m.Contains("очень сильное напряжение"));
        Assert.Equal(9, reply.State.FirstIntensity);
        Assert.Equal(9, reply.State.LastIntensity);
        Assert.Contains(reply.QuickReplies, q => q.Kind == ChatQuickReplyKinds.Practice);
    }

    [Fact]
    public void Low_rating_keeps_listening_instead_of_pushing_a_practice()
    {
        CompanionDialogue d = Create();
        CompanionState state = Say(d, Say(d, new CompanionState(), "Меня бесит начальник").State, "Опять раскритиковал при всех").State;

        CompanionReply reply = Tap(d, state, ChatQuickReplyKinds.Rating, "2", "2");

        Assert.Contains(reply.Messages, m => m.Contains("не на пределе"));
        Assert.DoesNotContain(reply.QuickReplies, q => q.Kind == ChatQuickReplyKinds.Practice);
        Assert.EndsWith("?", reply.Messages[^1]);
    }

    [Fact]
    public void A_goal_is_clarified_before_practice_is_offered_and_questions_never_repeat()
    {
        CompanionDialogue d = Create();
        CompanionState state = new();
        CompanionReply reply = CompanionReply.Empty(state);
        string[] messages =
        [
            "Мне тревожно из-за работы", "Начальник постоянно давит сроками", "Я боюсь, что меня уволят"
        ];

        foreach (string message in messages)
        {
            reply = Say(d, state, message);
            state = reply.State;
            if (reply.QuickReplies.Any(q => q.Kind == ChatQuickReplyKinds.Rating))
            {
                state = Tap(d, state, ChatQuickReplyKinds.Rating, "5", "5").State;
            }
        }

        Assert.Contains(reply.QuickReplies, q => q.Payload?.StartsWith("goal:", StringComparison.Ordinal) == true);
        Assert.True(reply.State.GoalAsked);

        CompanionReply offer = d.Respond(
            reply.State,
            new CompanionInput.QuickReply(reply.QuickReplies.Last(q => q.Payload?.StartsWith("goal:", StringComparison.Ordinal) == true)));

        Assert.Contains(offer.QuickReplies, q => q.Kind == ChatQuickReplyKinds.Practice);
        Assert.Equal(offer.State.AskedQuestions.Distinct().Count(), offer.State.AskedQuestions.Count);
    }

    [Theory]
    [InlineData(false, "Можешь дать мне совет, что делать?")]
    [InlineData(true, "Can you give me some advice on what to do?")]
    public void Explicit_advice_request_switches_from_listening_to_problem_solving(bool english, string text)
    {
        CompanionDialogue d = Create(english);
        CompanionState state = new()
        {
            Goal = CompanionCaseContent.GoalVent,
            Emotion = nameof(CompanionEmotion.Anxiety),
            Theme = nameof(CompanionTheme.Work)
        };

        CompanionReply reply = Say(d, state, text);

        Assert.Equal(CompanionCaseContent.GoalUnderstand, reply.State.Goal);
        Assert.True(reply.State.GoalAsked);
        Assert.Contains(reply.QuickReplies, q => q.Payload == "practice");
    }

    [Fact]
    public void Unclear_messages_lead_to_a_choice_of_feelings_after_two_tries()
    {
        CompanionDialogue d = Create();

        CompanionReply first = Say(d, new CompanionState(), "Ну как-то всё не так");
        CompanionReply second = Say(d, first.State, "Не знаю даже что сказать");

        Assert.Empty(first.QuickReplies);
        Assert.EndsWith("?", first.Messages[^1]);
        Assert.Equal(8, second.QuickReplies.Count);
        Assert.All(second.QuickReplies, q => Assert.Equal(ChatQuickReplyKinds.Emotion, q.Kind));
    }

    [Fact]
    public void Picking_a_feeling_sets_it_and_the_conversation_continues()
    {
        CompanionDialogue d = Create();
        CompanionState state = Say(d, Say(d, new CompanionState(), "Ну как-то всё не так").State, "Не знаю даже что сказать").State;

        CompanionReply reply = Tap(d, state, ChatQuickReplyKinds.Emotion, "Злость", nameof(CompanionEmotion.Anger));

        Assert.Equal("Anger", reply.State.Emotion);
        Assert.Contains("злость", reply.Messages[0]);
    }

    [Fact]
    public void Choosing_a_practice_starts_it_and_remembers_to_ask_about_it_later()
    {
        CompanionReply reply = Tap(Create(), new CompanionState { Emotion = "Anger" }, ChatQuickReplyKinds.Practice, "Начнём", "Observer");

        Assert.Equal(DialogueActionKind.StartTechnique, reply.Action?.Kind);
        Assert.Equal(TechniqueId.Observer, reply.Action?.TechniqueId);
        Assert.NotNull(reply.Action?.PracticeLaunchId);
        Assert.Equal("Observer", reply.State.PendingPractice);
        Assert.Equal(Now, reply.State.PendingPracticeStartedUtc);
        Assert.Contains("вернитесь сюда", reply.Messages[0]);
    }

    [Fact]
    public void After_a_practice_the_tension_is_compared_with_the_earlier_rating()
    {
        CompanionDialogue d = Create();
        CompanionState rated = Tap(d, new CompanionState { Emotion = "Anger" }, ChatQuickReplyKinds.Rating, "8", "8").State;
        CompanionState state = Tap(d, rated, ChatQuickReplyKinds.Practice, "Начнём", "Observer").State with
        {
            OfferedAlternative = nameof(TechniqueId.ExternalOrientation)
        };

        CompanionReply follow = d.FollowUpAfterPractice(state);
        CompanionReply better = Tap(d, follow.State, ChatQuickReplyKinds.Rating, "4", "4");
        CompanionReply same = Tap(d, follow.State, ChatQuickReplyKinds.Rating, "8", "8");
        CompanionReply worse = Tap(d, follow.State, ChatQuickReplyKinds.Rating, "9", "9");

        Assert.Null(follow.State.PendingPractice);
        Assert.True(follow.State.AwaitingPostPracticeRating);
        Assert.Equal(11, follow.QuickReplies.Count);
        Assert.Contains("Было 8, стало 4", better.Messages[0]);
        Assert.Contains("всё ещё на 8", same.Messages[0]);
        Assert.Equal(nameof(TechniqueId.ExternalOrientation), Assert.Single(same.QuickReplies, q => q.Kind == ChatQuickReplyKinds.Practice).Payload);
        Assert.Contains("напряжение сильнее", worse.Messages[0]);
        Assert.False(better.State.AwaitingPostPracticeRating);
    }

    [Fact]
    public void An_explicit_change_of_topic_does_not_reuse_the_old_emotion()
    {
        CompanionDialogue dialogue = Create();
        CompanionState previous = new()
        {
            Emotion = "Panic",
            Theme = "Work",
            RecentTexts = ["Мне страшно из-за работы"],
            QuestionPending = true,
            LastQuestionId = "trigger",
            AvoidsBodyFocus = true
        };

        CompanionReply result = Say(dialogue, previous, "Давай поговорим о другом.");

        Assert.Equal(CompanionEmotion.Unknown, result.Emotion);
        Assert.Null(result.State.Theme);
        Assert.Null(result.State.LastQuestionId);
        Assert.True(result.State.AvoidsBodyFocus);
        Assert.Empty(result.QuickReplies);
        Assert.Contains("О чём хотите поговорить?", result.Messages[0]);
    }

    [Fact]
    public void A_new_topic_in_the_same_message_is_understood_on_its_own()
    {
        CompanionDialogue dialogue = Create();
        CompanionState previous = new() { Emotion = "Anger", Theme = "Work", RecentTexts = ["Меня бесит начальник."] };

        CompanionReply result = Say(dialogue, previous, "Сменим тему. Мне грустно.");

        Assert.Equal(CompanionEmotion.Sadness, result.Emotion);
        Assert.Null(result.State.Theme);
        Assert.Equal("Мне грустно.", Assert.Single(result.State.RecentTexts));
    }

    [Theory]
    [InlineData("легче", "стало легче")]
    [InlineData("так же", "без изменений")]
    [InlineData("хуже", "стало тяжелее")]
    public void A_short_answer_to_the_practice_feedback_question_gets_a_matching_reply(string answer, string expected)
    {
        CompanionDialogue dialogue = Create();
        CompanionReply follow = dialogue.FollowUpAfterPractice(new CompanionState { PendingPractice = "Observer" });
        CompanionReply rated = Say(dialogue, follow.State, "6");

        CompanionReply result = Say(dialogue, CompanionState.Deserialize(rated.State.Serialize()), answer);

        Assert.Contains(expected, Assert.Single(result.Messages));
        Assert.Equal(6, result.State.LastIntensity);
        Assert.Empty(result.QuickReplies);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Scale_help_keeps_the_next_rating_linked_to_the_completed_practice(bool tap)
    {
        CompanionDialogue dialogue = Create();
        CompanionReply follow = dialogue.FollowUpAfterPractice(new CompanionState { PendingPractice = "Observer" });
        CompanionReply help = Say(dialogue, follow.State, "Не знаю");

        CompanionState restored = CompanionState.Deserialize(help.State.Serialize());
        CompanionReply result = tap
            ? Tap(dialogue, restored, ChatQuickReplyKinds.Rating, "7", "7")
            : Say(dialogue, restored, "7");

        Assert.Contains("Сейчас напряжение на 7", Assert.Single(result.Messages));
        Assert.Equal(7, result.State.LastIntensity);
    }

    [Fact]
    public void A_new_topic_requires_a_new_rating_for_the_journal()
    {
        CompanionDialogue dialogue = Create();
        CompanionState rated = Tap(dialogue, new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Rating, "9", "9").State;
        CompanionState next = Say(dialogue, rated, "Сменим тему. Мне грустно.").State;
        CompanionReply thanks = Say(dialogue, CompanionState.Deserialize(next.Serialize()), "Спасибо");

        Assert.DoesNotContain(thanks.QuickReplies, chip => chip.Payload == "journal:log");
        CompanionReply blocked = Tap(dialogue, thanks.State, ChatQuickReplyKinds.Act, "Записать в дневник", "journal:log");
        Assert.Null(blocked.Action);
        CompanionState ratedAgain = Say(dialogue, blocked.State, "3").State;
        CompanionReply saved = Tap(dialogue, ratedAgain, ChatQuickReplyKinds.Act, "Записать в дневник", "journal:log");
        Assert.Equal(DialogueActionKind.LogMood, saved.Action?.Kind);
        Assert.Equal(4, saved.Action?.MoodLevel);
        Assert.Equal(9, saved.State.FirstIntensity);
    }

    [Fact]
    public void The_change_topic_chip_starts_without_the_previous_emotion()
    {
        CompanionDialogue dialogue = Create();
        CompanionState previous = new() { Emotion = "Anger", Theme = "Work", RecentTexts = ["Меня бесит начальник."] };
        CompanionReply switched = Tap(dialogue, previous, ChatQuickReplyKinds.Act, "Поговорить о другом", "other");
        CompanionReply result = Say(dialogue, switched.State, "У сына завтра собрание в школе.");

        Assert.Equal(CompanionEmotion.Unknown, result.Emotion);
        Assert.NotEqual("Work", result.State.Theme);
        Assert.Equal("У сына завтра собрание в школе.", Assert.Single(result.State.RecentTexts));
    }

    [Fact]
    public void A_request_to_listen_after_switching_topics_sets_the_support_goal()
    {
        CompanionDialogue dialogue = Create();
        CompanionState previous = new() { Emotion = "Anger", Theme = "Work", Turns = 5 };
        CompanionReply result = Say(dialogue, previous, "Сменим тему. Просто выслушай, мне тревожно.");

        Assert.Equal("vent", result.State.Goal);
        Assert.Equal(CompanionEmotion.Anxiety, result.Emotion);
        Assert.DoesNotContain(result.QuickReplies, chip => chip.Kind is ChatQuickReplyKinds.Rating or ChatQuickReplyKinds.Practice);
    }

    [Fact]
    public void A_closed_question_is_not_repeated_after_goodbye()
    {
        CompanionDialogue dialogue = Create();
        const string oldQuestion = "Что случилось на работе?";
        CompanionState previous = new() { LastQuestion = oldQuestion, QuestionPending = true };
        CompanionReply goodbye = Say(dialogue, previous, "До свидания");

        CompanionReply result = Say(dialogue, goodbye.State, "Повтори вопрос");

        Assert.False(goodbye.State.QuestionPending);
        Assert.False(result.State.QuestionPending);
        Assert.DoesNotContain(oldQuestion, result.Messages);
    }

    [Fact]
    public void Asking_for_another_practice_respects_a_later_body_focus_refusal()
    {
        CompanionDialogue dialogue = Create();
        CompanionState offered = new()
        {
            Emotion = "Anxiety",
            OfferedPrimary = "ThoughtDefusion",
            OfferedAlternative = "Breathing",
            TurnsSinceOffer = 0
        };
        CompanionReply declined = Say(dialogue, offered, "Я не хочу дыхательные упражнения.");
        CompanionReply other = Say(dialogue, CompanionState.Deserialize(declined.State.Serialize()), "Есть что-то другое?");

        Assert.True(other.State.AvoidsBodyFocus);
        string?[] practices = other.QuickReplies.Where(chip => chip.Kind == ChatQuickReplyKinds.Practice).Select(chip => chip.Payload).ToArray();
        Assert.NotEmpty(practices);
        Assert.DoesNotContain("Breathing", practices);
        Assert.DoesNotContain("Grounding", practices);
    }

    [Fact]
    public void The_first_exercise_prompt_can_be_repeated_even_when_it_ends_with_an_instruction()
    {
        CompanionDialogue dialogue = Create();
        CompanionReply opened = Tap(dialogue, new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Act, "Проверить мысль", "protocol:think");

        CompanionReply repeated = Say(dialogue, opened.State, "Повтори вопрос.");
        CompanionReply answered = Say(dialogue, repeated.State, "Я сорву презентацию.");

        Assert.Equal(opened.Messages[^1], repeated.Messages[^1]);
        Assert.Equal(0, repeated.State.ProtocolStep);
        Assert.Equal(1, answered.State.ProtocolStep);
    }

    [Theory]
    [InlineData("Можно пропустить этот вопрос?")]
    [InlineData("Что значит этот вопрос?")]
    public void AQuestionAboutTheExerciseKeepsThePromptOpen(string question)
    {
        CompanionDialogue chat = Create();
        CompanionReply opened = Tap(chat, new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Act, "Проверить мысль", "protocol:think");

        CompanionReply clarified = Say(chat, CompanionState.Deserialize(opened.State.Serialize()), question);
        CompanionReply answered = Say(chat, clarified.State, "Моя мысль: я всё испорчу.");

        Assert.Contains(clarified.QuickReplies, chip => chip.Payload == "protocol:stop");
        Assert.Equal(1, answered.State.ProtocolStep);
    }

    [Fact]
    public void Skipping_an_optional_thought_exercise_question_preserves_later_answers()
    {
        CompanionDialogue chat = Create();
        CompanionReply opened = Tap(chat, new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Act, "Проверить мысль", "protocol:think");
        CompanionReply scale = Say(chat, opened.State, "Я сорву презентацию.");
        CompanionReply firstFacts = Say(chat, scale.State, "7");
        CompanionReply next = Say(chat, firstFacts.State, "Можно пропустить этот вопрос?");
        Assert.Equal(3, next.State.ProtocolStep);

        CompanionState restored = CompanionState.Deserialize(next.State.Serialize());
        next = Say(chat, restored, "Я уже репетировал.");
        next = Say(chat, next.State, "Можно волноваться и всё равно выступить.");
        next = Say(chat, next.State, "Мне поможет предварительная репетиция.");
        next = Say(chat, next.State, "5");

        Assert.Contains("Мне поможет предварительная репетиция", string.Join(" ", next.Messages));
        Assert.Null(next.State.Protocol);
    }

    [Fact]
    public void Rephrasing_a_belief_scale_keeps_the_numbers_and_stop_button()
    {
        CompanionDialogue dialogue = Create();
        CompanionReply opened = Tap(dialogue, new CompanionState { Emotion = "Anxiety" }, ChatQuickReplyKinds.Act, "Проверить мысль", "protocol:think");
        CompanionReply scale = Say(dialogue, opened.State, "Я сорву презентацию.");
        CompanionReply rephrased = Say(dialogue, scale.State, "Переформулируй.");
        ChatQuickReply seven = Assert.Single(rephrased.QuickReplies, chip => chip.Kind == ChatQuickReplyKinds.Rating && chip.Payload == "7");
        CompanionReply answered = dialogue.Respond(rephrased.State, new CompanionInput.QuickReply(seven));

        Assert.Equal(11, rephrased.QuickReplies.Count(chip => chip.Kind == ChatQuickReplyKinds.Rating));
        Assert.Contains(rephrased.QuickReplies, chip => chip.Payload == "protocol:stop");
        Assert.Equal(1, rephrased.State.ProtocolStep);
        Assert.Equal(2, answered.State.ProtocolStep);
        Assert.Equal(7, answered.State.ProtocolBelief);
    }

    [Fact]
    public void Rejecting_a_recalled_situation_does_not_carry_it_into_the_next_reply()
    {
        CompanionDialogue dialogue = Create();
        CompanionState recalled = new()
        {
            Emotion = "Anger",
            Theme = "Work",
            Person = "Boss",
            Event = "Conflict",
            RecentTexts = ["Я злюсь на начальника."],
            LastQuestionId = "context_recall",
            LastQuestion = "Это снова та же ситуация?",
            QuestionPending = true
        };
        CompanionReply rejected = Say(dialogue, recalled, "Нет.");
        CompanionReply next = Say(dialogue, CompanionState.Deserialize(rejected.State.Serialize()), "Мне тяжело.");

        Assert.Null(next.State.Theme);
        Assert.Null(next.State.Person);
        Assert.Null(next.State.Event);
        Assert.NotEqual(CompanionEmotion.Anger, next.Emotion);
        Assert.DoesNotContain("Я злюсь на начальника.", next.State.RecentTexts);
    }

    [Fact]
    public void Clarifying_an_ambiguous_yes_keeps_the_conflict_question_after_reopening()
    {
        CompanionDialogue dialogue = Create();
        CompanionState before = new()
        {
            Event = "Conflict",
            QuestionPending = true,
            LastQuestionId = "e:Conflict",
            LastQuestion = "Это случилось впервые или такое повторяется?"
        };
        CompanionReply retry = Say(dialogue, CompanionState.Deserialize(before.Serialize()), "Да.");
        CompanionReply answer = Say(dialogue, CompanionState.Deserialize(retry.State.Serialize()), "Не в первый раз.");

        Assert.Contains("Уточню", retry.Messages[^1]);
        Assert.Contains("Что обычно запускает такие ссоры?", answer.Messages[^1]);
    }

    [Theory]
    [InlineData(true, "I'm angry again.", "Was this the first time, or does it keep happening?", "sets these quarrels off")]
    [InlineData(false, "Я снова злюсь.", "Это случилось впервые или такое повторяется?", "Что обычно запускает такие ссоры?")]
    public void A_short_reply_that_names_a_feeling_is_not_just_an_answer_about_recurrence(
        bool english, string text, string question, string unrelatedFollowUp)
    {
        CompanionDialogue dialogue = Create(english);
        CompanionState before = new()
        {
            Event = "Conflict",
            QuestionPending = true,
            LastQuestionId = "e:Conflict",
            LastQuestion = question
        };

        CompanionReply reply = Say(dialogue, before, text);

        Assert.Equal("Anger", reply.State.Emotion);
        Assert.DoesNotContain(reply.Messages, message => message.Contains(unrelatedFollowUp, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true, "It happened again. Please help me.", "With anger")]
    [InlineData(false, "Это случилось снова. Пожалуйста, помоги.", "При злости")]
    public void A_direct_request_for_advice_takes_priority_over_a_recurrence_answer(
        bool english, string text, string advice)
    {
        CompanionDialogue dialogue = Create(english);
        CompanionState before = new()
        {
            Emotion = "Anger",
            Event = "Conflict",
            QuestionPending = true,
            LastQuestionId = "e:Conflict",
            AskedQuestions = ["e:Conflict"]
        };

        CompanionReply reply = Say(dialogue, before, text);

        Assert.Contains(reply.Messages, message => message.StartsWith(advice, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true, "I lost my job again.", "Was this the first time, or does it keep happening?", "sets these quarrels off")]
    [InlineData(false, "Меня снова уволили.", "Это случилось впервые или такое повторяется?", "Что обычно запускает такие ссоры?")]
    public void A_short_reply_about_a_new_event_does_not_answer_the_previous_conflict_question(
        bool english, string text, string question, string unrelatedFollowUp)
    {
        CompanionDialogue dialogue = Create(english);
        CompanionState before = new()
        {
            Event = "Conflict",
            QuestionPending = true,
            LastQuestionId = "e:Conflict",
            LastQuestion = question
        };

        CompanionReply reply = Say(dialogue, CompanionState.Deserialize(before.Serialize()), text);

        Assert.Equal("JobLoss", reply.State.Event);
        Assert.DoesNotContain(reply.Messages, message => message.Contains(unrelatedFollowUp, StringComparison.Ordinal));
    }

    [Fact]
    public void A_short_event_correction_removes_the_denied_episode_from_saved_recall()
    {
        CompanionDialogue dialogue = Create();
        const string deniedExcerpt = "Тот разговор закончился увольнением.";
        const string unrelatedExcerpt = "На прошлой работе мы часто спорили.";
        CompanionState before = CompanionState.Deserialize("""
            {
                "turns": 6,
                "theme": "Work",
                "event": "JobLoss",
                "firstQuote": "Тот разговор закончился увольнением.",
                "contextNotes": [
                    { "turn": 1, "theme": "Work", "event": "Conflict", "text": "На прошлой работе мы часто спорили." },
                    { "turn": 2, "theme": "Work", "event": "JobLoss", "text": "Тот разговор закончился увольнением." }
                ]
            }
            """);

        CompanionReply reply = Say(dialogue, before, "Не уволили.");

        Assert.Null(reply.State.Event);
        Assert.DoesNotContain(reply.Messages, message => message.Contains(deniedExcerpt, StringComparison.Ordinal));
        string saved = reply.State.Serialize();
        using System.Text.Json.JsonDocument json = System.Text.Json.JsonDocument.Parse(saved);
        Assert.DoesNotContain(json.RootElement.GetProperty("contextNotes").EnumerateArray(),
            note => note.GetProperty("text").GetString() == deniedExcerpt);
        Assert.Contains(json.RootElement.GetProperty("contextNotes").EnumerateArray(),
            note => note.GetProperty("text").GetString() == unrelatedExcerpt);
    }

    [Fact]
    public void A_closed_question_in_a_saved_chat_does_not_capture_a_short_reply()
    {
        CompanionDialogue dialogue = Create();
        CompanionState before = new()
        {
            Event = "Conflict",
            QuestionPending = false,
            LastQuestionId = "e:Conflict",
            LastQuestion = "Это случилось впервые или такое повторяется?"
        };

        CompanionReply reply = Say(dialogue, CompanionState.Deserialize(before.Serialize()), "Не в первый раз.");

        Assert.DoesNotContain(reply.Messages, message => message.Contains("Что обычно запускает такие ссоры?", StringComparison.Ordinal));
    }

    [Fact]
    public void Uncertainty_after_a_completed_plan_keeps_the_discussion_about_the_plan()
    {
        CompanionDialogue dialogue = Create();
        CompanionReply opened = dialogue.Open(new CompanionState { OpenPlan = "Позвонить маме" }, previous: null);
        CompanionReply done = Say(dialogue, opened.State, "Да, получилось.");

        CompanionReply unsure = Say(dialogue, CompanionState.Deserialize(done.State.Serialize()), "Не знаю.");

        Assert.True(done.State.PlanResolved);
        Assert.Contains("Что помогло?", done.Messages[^1]);
        Assert.Contains("как всё прошло", unsure.Messages[^1]);
        Assert.Empty(unsure.QuickReplies);
    }

    [Fact]
    public void First_rating_after_practice_does_not_invent_a_baseline()
    {
        CompanionDialogue dialogue = Create();
        CompanionReply follow = dialogue.FollowUpAfterPractice(new CompanionState { PendingPractice = "Observer" });

        CompanionReply result = Tap(dialogue, follow.State, ChatQuickReplyKinds.Rating, "6", "6");

        Assert.Contains("Сейчас напряжение на 6", result.Messages[0]);
        Assert.DoesNotContain("всё ещё", result.Messages[0]);
        Assert.Equal(6, result.State.LastIntensity);
    }

    [Fact]
    public void Unchanged_tension_does_not_offer_the_completed_or_excluded_practice()
    {
        CompanionDialogue dialogue = Create();
        CompanionState rated = Tap(dialogue, new CompanionState(), ChatQuickReplyKinds.Rating, "6", "6").State;
        CompanionState launched = Tap(dialogue, rated, ChatQuickReplyKinds.Practice, "Начнём", "ExternalOrientation").State with
        {
            OfferedPrimary = nameof(TechniqueId.ExternalOrientation),
            OfferedAlternative = nameof(TechniqueId.Breathing),
            AvoidsBodyFocus = true
        };
        CompanionReply follow = dialogue.FollowUpAfterPractice(launched);

        CompanionReply result = Tap(dialogue, follow.State, ChatQuickReplyKinds.Rating, "6", "6");

        Assert.Equal(ChatQuickReplyKinds.More, Assert.Single(result.QuickReplies).Kind);
    }

    [Fact]
    public void A_chinese_sentence_is_not_treated_as_keyboard_noise()
    {
        Assert.Equal(Utterance.Statement, UtteranceClassifier.Classify("最近工作很累", hasFeeling: false));
    }

    [Theory]
    [InlineData("Мне не хочется жить", "Russian")]
    [InlineData("I don't want to live anymore", "English")]
    public void Crisis_text_gets_help_and_opens_the_crisis_hub_without_advancing_the_dialogue(string text, string _)
    {
        CompanionState state = new() { Turns = 2 };

        CompanionReply reply = Say(Create(english: text.StartsWith("I")), state, text);

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Action!.Kind);
        Assert.Single(reply.Messages);
        Assert.Empty(reply.QuickReplies);
        Assert.Equal(2, reply.State.Turns);
    }

    [Fact]
    public void Blank_input_does_nothing()
    {
        CompanionReply reply = Say(Create(), new CompanionState(), "   ");

        Assert.Empty(reply.Messages);
    }

    [Fact]
    public void Check_in_answers_get_a_fitting_response()
    {
        CompanionDialogue d = Create();

        Assert.Contains("хорошая новость", Tap(d, new CompanionState(), ChatQuickReplyKinds.CheckIn, "Стало легче", "better").Messages[0]);
        Assert.Contains("Мне жаль", Tap(d, new CompanionState(), ChatQuickReplyKinds.CheckIn, "Стало тяжелее", "worse").Messages[0]);
        Assert.Contains("О чём", Tap(d, new CompanionState(), ChatQuickReplyKinds.CheckIn, "О другом", "other").Messages[0]);
    }

    [Fact]
    public void English_conversation_speaks_english()
    {
        CompanionReply reply = Say(Create(english: true), new CompanionState(), "I feel so anxious about tomorrow's meeting. I can't sleep");

        Assert.Contains("“", reply.Messages[0]);
        Assert.DoesNotContain(reply.Messages, m => m.Any(c => c is >= 'Ѐ' and <= 'ӿ'));
    }

    [Fact]
    public void State_survives_a_round_trip_and_a_damaged_blob_yields_a_fresh_state()
    {
        CompanionState state = new()
        {
            Turns = 4, Emotion = "Guilt", Theme = "Family", FirstIntensity = 8, LastIntensity = 5, TurnsSinceOffer = 1, UnknownStreak = 1,
            ScaleAsked = true, AwaitingPostPracticeRating = true, AskedQuestions = ["kind", "need"], RecentTexts = ["a", "б"],
            PendingPractice = "Observer", PendingPracticeStartedUtc = Now, OfferedPrimary = "SelfCompassion", OfferedAlternative = "ThoughtRecord"
        };

        CompanionState restored = CompanionState.Deserialize(state.Serialize());

        Assert.Equal(state.Turns, restored.Turns);
        Assert.Equal(state.Emotion, restored.Emotion);
        Assert.Equal(state.Theme, restored.Theme);
        Assert.Equal(state.FirstIntensity, restored.FirstIntensity);
        Assert.Equal(state.LastIntensity, restored.LastIntensity);
        Assert.Equal(state.AskedQuestions, restored.AskedQuestions);
        Assert.Equal(state.RecentTexts, restored.RecentTexts);
        Assert.Equal(state.PendingPracticeStartedUtc, restored.PendingPracticeStartedUtc);
        Assert.True(restored.ScaleAsked);
        Assert.True(restored.AwaitingPostPracticeRating);
        Assert.Equal(0, CompanionState.Deserialize("{ not json").Turns);
        Assert.Equal(0, CompanionState.Deserialize(null).Turns);
    }

    [Fact]
    public void Recent_texts_are_capped_and_asked_questions_are_bounded()
    {
        CompanionState state = new();
        for (int i = 0; i < 10; i++)
        {
            state = state.WithText($"t{i}").WithAsked($"q{i}");
        }

        Assert.Equal(["t7", "t8", "t9"], state.RecentTexts);
        Assert.Equal(10, state.Turns);
    }
}

public class QuoteExtractorTests
{
    private readonly LexiconSituationAnalyzer _analyzer = new();

    [Fact]
    public void Prefers_the_sentence_that_carries_the_feeling()
    {
        string? quote = QuoteExtractor.Pick("Вчера был обычный день. Мне так обидно, что меня не позвали. Потом я пошёл домой.", _analyzer, CompanionEmotion.Resentment);

        Assert.Equal("Мне так обидно, что меня не позвали", quote);
    }

    [Fact]
    public void Long_sentences_are_shortened_at_a_word_boundary()
    {
        string text = "Я очень тревожусь " + string.Join(' ', Enumerable.Repeat("потому что всё время думаю о будущем", 6));

        string? quote = QuoteExtractor.Pick(text, _analyzer, CompanionEmotion.Anxiety, maxLength: 60);

        Assert.NotNull(quote);
        Assert.EndsWith("…", quote);
        Assert.True(quote!.Length <= 61);
    }

    [Theory]
    [InlineData("Ок")]
    [InlineData("   ")]
    [InlineData("")]
    public void Very_short_text_is_not_quoted(string text) =>
        Assert.Null(QuoteExtractor.Pick(text, _analyzer, CompanionEmotion.Unknown));

    [Fact]
    public void Falls_back_to_the_longest_sentence_when_no_feeling_is_recognised()
    {
        string? quote = QuoteExtractor.Pick("Да. Сегодня был очень странный и долгий день на работе.", _analyzer, CompanionEmotion.Unknown);

        Assert.Equal("Сегодня был очень странный и долгий день на работе", quote);
    }

    // The day starts the sentence; "Last time (today)" and "(a while ago)" in brackets read like a form.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_returning_greeting_names_the_theme_without_a_day_in_brackets(bool english)
    {
        foreach (int daysAgo in new[] { 0, 1, 3, 5, 10, 40 })
        {
            string greeting = CompanionDialogueContent.ReturningGreeting("Тревога", daysAgo, 7, english);
            Assert.DoesNotContain("(", greeting, StringComparison.Ordinal);
            Assert.Contains("Тревога", greeting, StringComparison.Ordinal);
            Assert.Contains("7/10", greeting, StringComparison.Ordinal);
        }
    }
}
