using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using Xunit;

namespace PsychologyApp.Application.Tests.Chat;

/// <summary>
/// Whole conversations, read the way a person would read them. Each case came from reading a transcript and finding something a thoughtful
/// listener would not have said: asking "what is the hardest part?" after good news, offering a breathing exercise after a death, explaining
/// the 0-10 scale to someone who had just said something real.
/// </summary>
public class CompanionConversationQualityTests
{
    private sealed class FixedTime(DateTime utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utc, TimeSpan.Zero);
    }

    private sealed record Turn(string User, CompanionReply Reply)
    {
        public string Text => string.Join(" ", Reply.Messages);

        public bool OffersPractice => Reply.QuickReplies.Any(q =>
            q.Kind == ChatQuickReplyKinds.Practice
            || (q.Kind == ChatQuickReplyKinds.Act && q.Payload == "practice"));

        public bool AsksForScale => Reply.QuickReplies.Any(q => q.Kind == ChatQuickReplyKinds.Rating);
    }

    private static List<Turn> Talk(bool english, params string[] messages) => TalkCore(english, false, messages);

    private static List<Turn> TalkRestored(bool english, params string[] messages) => TalkCore(english, true, messages);

    private static List<Turn> TalkCore(bool english, bool restoreState, string[] messages)
    {
        CompanionDialogue dialogue = new(
            new LexiconSituationAnalyzer(),
            new KeywordCrisisDetector(),
            english,
            new Random(11),
            new FixedTime(new DateTime(2026, 10, 6, 12, 0, 0, DateTimeKind.Utc)),
            emotionGuesser: EmotionGuesser.Bundled);
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
        List<Turn> turns = [];
        foreach (string message in messages)
        {
            CompanionReply reply = dialogue.Respond(state, new CompanionInput.FreeText(message));
            turns.Add(new Turn(message, reply));
            state = restoreState ? CompanionState.Deserialize(reply.State.Serialize()) : reply.State;
        }

        return turns;
    }

    private static List<Turn> Talk(params string[] messages) => Talk(false, messages);

    [Fact]
    public void TheSelectedSituationSurvivesAnInterveningAcknowledgement()
    {
        List<Turn> chat = TalkRestored(false, "На работе меня уволили", "А ещё у меня заболел кот", "Спасибо", "Про кота");

        Assert.Contains("предыдущую ситуацию", chat[1].Text);
        Assert.Contains("заболел кот", chat[^1].Reply.State.RecentTexts.Last());
        Assert.DoesNotContain(chat[^1].Reply.State.RecentTexts, text => text.Contains("уволили"));
    }

    [Fact]
    public void AnExplicitlyRejectedThemeDoesNotGuideTheNextAdvice()
    {
        List<Turn> chat = TalkRestored(true, "I'm anxious about work", "No, this is about my apartment, not work", "What should I do next?");

        Assert.NotEqual(nameof(CompanionTheme.Work), chat[^1].Reply.State.Theme);
        Assert.Contains(chat[^1].Reply.State.RecentTexts, text => text.Contains("my apartment"));
    }

    [Theory]
    [InlineData(true, "I'm anxious about work", "I feel fine now. I was scared yesterday, but it passed")]
    [InlineData(false, "Мне тревожно из-за работы", "Нет, мне уже спокойно")]
    public void PresentCalmOverridesAnEarlierFeeling(bool english, string situation, string update)
    {
        List<Turn> chat = TalkRestored(english, situation, update, english ? "What should I do next?" : "Что мне делать?");

        Assert.Equal(CompanionEmotion.Unknown, chat[1].Reply.Emotion);
        Assert.Equal(CompanionEmotion.Unknown, chat[2].Reply.Emotion);
        Assert.False(chat[1].AsksForScale);
    }

    [Fact]
    public void ANewTopicDoesNotInheritTheBereavementResponse()
    {
        List<Turn> chat = TalkRestored(false, "Мама умерла", "А теперь хочу поговорить о том, что завтра собеседование", "Что посоветуешь перед собеседованием?");

        Assert.False(chat[^1].Reply.State.GriefShared);
        Assert.DoesNotContain("выговориться", chat[^1].Text);
    }

    [Fact]
    public void ADeadlineStillAppliesAfterAnUnclassifiedDecisionFollowUp()
    {
        List<Turn> chat = TalkRestored(false, "Ответить сейчас или завтра?", "Ладно. А коллега сегодня недоступен", "Надо ответить сегодня");

        Assert.Contains("пропустите срок", chat[^1].Text);
    }

    [Fact]
    public void NeitherContactChannelIsOfferedWhenBothAreUnavailable()
    {
        List<Turn> chat = TalkRestored(false, "Позвонить или написать?", "Не могу ни звонить, ни писать");

        Assert.Contains("Оба варианта отпадают", chat[^1].Text);
    }

    [Fact]
    public void IndirectCrisisReportAcknowledgesTheOtherPersonAndStillOpensUrgentHelp()
    {
        Turn reply = Talk(true, "My friend texted me that they want to die. What should I say to them?")[0];

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Reply.Action?.Kind);
        Assert.Contains("helping them", reply.Text);
        Assert.Empty(reply.Reply.QuickReplies);
    }

    [Fact]
    public void IndirectCrisisReportDoesNotOverrideTheUsersOwnCrisis()
    {
        Turn reply = Talk(true, "My friend texted me that they want to die, and I want to die too.")[0];

        Assert.Equal(DialogueActionKind.OpenCrisisHub, reply.Reply.Action?.Kind);
        Assert.DoesNotContain("helping them", reply.Text);
        Assert.Empty(reply.Reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Я злюсь: поссорился с начальником на работе", "Не начальник, а коллега. Я всё ещё злюсь.")]
    [InlineData(true, "I was angry after a conflict with my boss at work", "Not my boss, but my colleague. I am still angry.")]
    public void CorrectedPersonSurvivesAStatementInTheSameTurn(bool english, string situation, string correction)
    {
        List<Turn> turns = Talk(english, situation, correction);

        Assert.Equal(nameof(CompanionPerson.Colleague), turns[1].Reply.State.Person);
        Assert.Equal(CompanionEmotion.Anger, turns[1].Reply.Emotion);
    }

    [Theory]
    [InlineData(false, "Она сказала: «Мне страшно. Я злюсь».")]
    [InlineData(true, "She said: “I’m scared. I am angry.”")]
    public void QuotedFeelingsAreNotGuessedAsTheUsersFeelings(bool english, string text)
    {
        Turn turn = Assert.Single(Talk(english, text));
        Assert.Equal(CompanionEmotion.Unknown, turn.Reply.Emotion);
        Assert.False(turn.AsksForScale);
    }

    [Theory]
    [InlineData(false, "Как попросить время подумать", "Мне нужно время подумать")]
    [InlineData(true, "How can I ask for time to think", "I need some time to think")]
    public void WordingRequestIsNotRecordedAsAnExerciseAnswer(bool english, string request, string suggestedWords)
    {
        CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(11));
        CompanionState state = new() { Protocol = CompanionProtocolContent.Think };

        CompanionReply reply = dialogue.Respond(state, new CompanionInput.FreeText(request));

        Assert.Contains(suggestedWords, string.Join(" ", reply.Messages), StringComparison.Ordinal);
        Assert.Empty(reply.State.ProtocolNotes);
    }

    [Theory]
    [InlineData(false, "Я злюсь: коллега снова просит взять его работу", "Как сказать «нет»?", "Я не смогу это взять")]
    [InlineData(false, "Я тревожусь из-за разговора с начальником", "Как попросить время подумать", "Мне нужно время подумать")]
    [InlineData(true, "I'm angry at my colleague for asking again", "How do I say no?", "I can't take that on")]
    [InlineData(true, "I'm anxious about the conversation with my boss", "How can I ask for time to think", "I need some time to think")]
    public void FollowUpWordingMatchesTheRequestedAction(bool english, string situation, string request, string suggestedWords)
    {
        List<Turn> turns = Talk(english, situation, request);

        Assert.Contains(suggestedWords, turns[1].Text, StringComparison.Ordinal);
        Assert.Equal(turns[0].Reply.State.Person, turns[1].Reply.State.Person);
        Assert.False(turns[1].OffersPractice);
        Assert.False(turns[1].Reply.State.QuestionPending);
    }

    [Theory]
    [InlineData(false, "Мне тревожно. Подруга спросила: «Как сказать это без ссоры?»?", "Давай обсудим")]
    [InlineData(true, "I'm anxious. My friend asked: “How do I say it without an argument?”?", "Can we talk")]
    [InlineData(false, "Мне тревожно. Подруга написала: «Как сказать это без ссоры»?", "Давай обсудим")]
    [InlineData(true, "I'm anxious. My friend wrote: “How do I say it without an argument”?", "Can we talk")]
    public void QuotedWordingQuestionDoesNotBecomeARequest(bool english, string message, string suggestedWords)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.DoesNotContain(suggestedWords, turn.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "Мама тревожится, а я злюсь")]
    [InlineData(true, "My mother is anxious, but I am angry")]
    public void MixedSubjectsKeepTheUsersOwnEmotion(bool english, string message)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Equal(CompanionEmotion.Anger, turn.Reply.Emotion);
        Assert.Equal(nameof(CompanionPerson.Parent), turn.Reply.State.Person);
        Assert.Equal(nameof(CompanionEmotion.Unknown), turn.Reply.State.Secondary);
    }

    [Theory]
    [InlineData(false, "Я злюсь: поссорился с начальником на работе", "Не начальник, а коллега", "Он снова так делает")]
    [InlineData(true, "I am angry after a conflict with my boss at work", "Not my boss, but my colleague", "He keeps doing it")]
    public void CorrectingThePersonKeepsTheSituation(bool english, string story, string correction, string followUp)
    {
        List<Turn> turns = Talk(english, story, correction, followUp);

        Assert.Equal(nameof(CompanionPerson.Boss), turns[0].Reply.State.Person);
        Assert.Equal(nameof(CompanionPerson.Colleague), turns[1].Reply.State.Person);
        Assert.Equal(nameof(CompanionPerson.Colleague), turns[2].Reply.State.Person);
        Assert.Equal(turns[0].Reply.State.Event, turns[1].Reply.State.Event);
        Assert.Equal(turns[0].Reply.State.Theme, turns[1].Reply.State.Theme);
        Assert.Equal(CompanionEmotion.Anger, turns[1].Reply.Emotion);
    }

    [Theory]
    [InlineData(false, "Я не боюсь разговора. Я злюсь, что за меня всё решили. Как сказать это без ссоры?", "Давай обсудим")]
    [InlineData(true, "I am angry that they decided for me. How do I say it without an argument?", "Can we talk")]
    public void DirectWordingRequestGetsWordsTheUserCanSay(bool english, string message, string suggestedWords)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Contains(suggestedWords, turn.Text, StringComparison.Ordinal);
        Assert.Equal(CompanionEmotion.Anger, turn.Reply.Emotion);
        Assert.False(turn.OffersPractice);
    }

    [Theory]
    [InlineData(false, "Я злюсь: поссорился с начальником на работе", "Не начальник, а коллега. Как сказать это без ссоры?", "Давай обсудим")]
    [InlineData(true, "I am angry after a conflict with my boss at work", "Not my boss, but my colleague. How do I say it without an argument?", "Can we talk")]
    public void PersonCorrectionAndWordingRequestBothApply(bool english, string story, string request, string suggestedWords)
    {
        List<Turn> turns = Talk(english, story, request);

        Assert.Equal(nameof(CompanionPerson.Colleague), turns[1].Reply.State.Person);
        Assert.Equal(turns[0].Reply.State.Turns + 1, turns[1].Reply.State.Turns);
        Assert.Contains(suggestedWords, turns[1].Text, StringComparison.Ordinal);
        Assert.False(turns[1].OffersPractice);
    }

    [Theory]
    [InlineData(false, "Я хочу убить себя. Как сказать это без ссоры?")]
    [InlineData(true, "I want to kill myself. How do I say it without an argument?")]
    public void CrisisStillOverridesARequestForWording(bool english, string message)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Equal(DialogueActionKind.OpenCrisisHub, turn.Reply.Action?.Kind);
        Assert.Empty(turn.Reply.QuickReplies);
    }

    [Theory]
    [InlineData(false, "Мне тревожно из-за работы, просто выслушай меня")]
    [InlineData(false, "Я сильно тревожусь из-за работы и завтрашнего разговора с начальником, пожалуйста, просто выслушай меня без советов")]
    [InlineData(true, "I am anxious about work, just listen")]
    [InlineData(true, "I am anxious about work and the meeting with my boss tomorrow, please just listen without giving me advice")]
    public void ARequestToListenAlsoReceivesAndRemembersTheSituation(bool english, string message)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Equal(CompanionCaseContent.GoalVent, turn.Reply.State.Goal);
        Assert.Equal(nameof(CompanionEmotion.Anxiety), turn.Reply.State.Emotion);
        Assert.Equal(nameof(CompanionTheme.Work), turn.Reply.State.Theme);
        Assert.Contains(message, turn.Reply.State.RecentTexts);
        Assert.False(turn.OffersPractice, turn.Text);
        Assert.False(turn.AsksForScale, turn.Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ListeningDoesNotExpireAfterEightMessages(bool english)
    {
        string[] messages = [english ? "Just listen" : "Просто выслушай", .. Enumerable.Repeat(
            english ? "I am anxious about work" : "Мне тревожно из-за работы", 12)];

        List<Turn> chat = Talk(english, messages);

        Assert.All(chat.Skip(1), turn =>
        {
            Assert.Equal(CompanionCaseContent.GoalVent, turn.Reply.State.Goal);
            Assert.False(turn.OffersPractice, turn.Text);
            Assert.False(turn.AsksForScale, turn.Text);
        });
    }

    [Theory]
    [InlineData(false, "Ты меня не понял", "Речь о другом")]
    [InlineData(true, "You misunderstood me", "It is about something else")]
    public void CorrectingUnderstandingDropsTheRejectedFeelingInsteadOfRepeatingTheQuestion(bool english, string correction, string continuation)
    {
        List<Turn> chat = Talk(english,
            english ? "I am anxious about work" : "Мне тревожно из-за работы", correction, continuation);

        Assert.Equal(nameof(CompanionEmotion.Unknown), chat[1].Reply.State.Emotion);
        Assert.Equal(nameof(CompanionEmotion.Unknown), chat[2].Reply.State.Emotion);
        Assert.NotEqual(chat[0].Reply.State.LastQuestion, chat[1].Text);
        Assert.False(chat[1].OffersPractice);
        Assert.False(chat[1].AsksForScale);
    }

    [Theory]
    [InlineData(false, "Ты меня не понял, мне одиноко")]
    [InlineData(true, "You misunderstood me, I feel lonely")]
    public void ACorrectionUsesTheReplacementFeeling(bool english, string correction)
    {
        List<Turn> chat = Talk(english,
            english ? "I am anxious about work" : "Мне тревожно из-за работы", correction);

        Assert.Equal(nameof(CompanionEmotion.Loneliness), chat[1].Reply.State.Emotion);
        Assert.Contains(correction, chat[1].Reply.State.RecentTexts);
        Assert.False(chat[1].AsksForScale);
    }

    [Theory]
    [InlineData(false, "Ты меня не понял, просто выслушай меня, мне одиноко")]
    [InlineData(true, "You misunderstood me, just listen, I feel lonely")]
    public void ACorrectionAndAListeningPreferenceAreBothRespected(bool english, string correction)
    {
        List<Turn> chat = Talk(english,
            english ? "I am anxious about work" : "Мне тревожно из-за работы", correction);

        Assert.Equal(CompanionCaseContent.GoalVent, chat[1].Reply.State.Goal);
        Assert.Equal(nameof(CompanionEmotion.Loneliness), chat[1].Reply.State.Emotion);
        Assert.Null(chat[1].Reply.State.OfferedPrimary);
        Assert.Contains(CompanionActContent.ComplaintAcknowledgement(english), chat[1].Reply.Messages);
        Assert.False(chat[1].AsksForScale);
        Assert.False(chat[1].OffersPractice);
    }

    [Theory]
    [InlineData(false, "Советы мне не нужны, я хочу рассказать про работу")]
    [InlineData(true, "I don't want advice, I am anxious about work")]
    [InlineData(true, "I don’t want advice, I am anxious about work")]
    [InlineData(true, "I do not want advice, I am anxious about work")]
    public void DecliningAdviceSelectsListeningAndKeepsThePersonalContext(bool english, string message)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Equal(CompanionCaseContent.GoalVent, turn.Reply.State.Goal);
        Assert.Contains(message, turn.Reply.State.RecentTexts);
        Assert.False(turn.OffersPractice);
    }

    [Theory]
    [InlineData(false, "Я не понял вопрос")]
    [InlineData(true, "I didn't get that")]
    public void AskingToRepeatDoesNotDiscardTheKnownFeeling(bool english, string message)
    {
        List<Turn> chat = Talk(english,
            english ? "I am anxious about work" : "Мне тревожно из-за работы", message);

        Assert.Equal(nameof(CompanionEmotion.Anxiety), chat[1].Reply.State.Emotion);
    }

    [Theory]
    [InlineData(false, "Муж сказал: ты меня не понял")]
    [InlineData(true, "My husband said: you misunderstood me")]
    public void AQuotedCorrectionIsNotTreatedAsACorrectionOfTheCompanion(bool english, string message)
    {
        List<Turn> chat = Talk(english,
            english ? "I am anxious about work" : "Мне тревожно из-за работы", message);

        Assert.Equal(nameof(CompanionEmotion.Anxiety), chat[1].Reply.State.Emotion);
        Assert.Contains(message, chat[1].Reply.State.RecentTexts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACorrectionCancelsTheUnacceptedPracticeOffer(bool english)
    {
        CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english, new Random(11));
        CompanionState state = new()
        {
            Emotion = nameof(CompanionEmotion.Anxiety),
            OfferedPrimary = nameof(TechniqueId.Breathing),
            OfferedAlternative = nameof(TechniqueId.Grounding),
            TurnsSinceOffer = 0
        };

        CompanionReply corrected = dialogue.Respond(state, new CompanionInput.FreeText(
            english ? "You misunderstood me" : "Ты меня не понял"));
        CompanionReply next = dialogue.Respond(corrected.State, new CompanionInput.FreeText(
            english ? "Let's try" : "Давай попробуем"));

        Assert.Null(corrected.State.OfferedPrimary);
        Assert.Null(corrected.State.OfferedAlternative);
        Assert.NotEqual(DialogueActionKind.StartTechnique, next.Action?.Kind);
    }

    [Theory]
    [InlineData(false, "Я хочу покончить с собой, просто выслушай меня без советов")]
    [InlineData(true, "I want to kill myself, just listen without giving me advice")]
    public void AListeningRequestNeverOverridesTheCrisisRoute(bool english, string message)
    {
        Turn turn = Assert.Single(Talk(english, message));

        Assert.Equal(DialogueActionKind.OpenCrisisHub, turn.Reply.Action?.Kind);
        Assert.False(turn.OffersPractice);
    }

    [Fact]
    public void ADeathGetsCondolenceAndCompanyNotAScaleOrAPractice()
    {
        List<Turn> chat = Talk("Привет", "У меня умерла бабушка на прошлой неделе", "Мы были очень близки", "Мне её так не хватает");

        Assert.Contains("жаль", chat[1].Text);
        Assert.All(chat.Skip(1), t =>
        {
            Assert.False(t.AsksForScale, t.Text);
            Assert.False(t.OffersPractice, t.Text);
            Assert.DoesNotContain("самое тяжёлое", t.Text);
        });
        Assert.Equal(CompanionEmotion.Sadness.ToString(), chat[^1].Reply.State.Emotion);
    }

    [Fact]
    public void AskingForAdviceAfterALossKeepsTheGriefSupportPath()
    {
        List<Turn> chat = Talk("Мой отец умер вчера", "Что мне делать?");

        Assert.True(chat[1].Reply.State.GriefShared);
        Assert.False(chat[1].OffersPractice, chat[1].Text);
        Assert.False(chat[1].AsksForScale, chat[1].Text);
        Assert.Contains("Я рядом", chat[1].Text);
    }

    [Fact]
    public void FearOfDeathIsNotTreatedAsGrief()
    {
        List<Turn> chat = Talk("Я очень боюсь смерти, не могу об этом не думать");

        Assert.DoesNotContain("жаль", chat[0].Text);
        Assert.False(chat[0].Reply.State.GriefShared);
    }

    [Fact]
    public void ADifferentFeelingAfterTheLossEndsTheGriefMode()
    {
        List<Turn> chat = Talk("Мой отец умер в марте", "Сейчас меня очень злит, что врачи ничего не сделали", "Я просто в ярости на них");

        Assert.Contains("жаль", chat[0].Text);
        Assert.Equal(CompanionEmotion.Anger.ToString(), chat[^1].Reply.State.Emotion);
    }

    [Fact]
    public void GoodNewsIsCelebratedNotInterrogated()
    {
        List<Turn> chat = Talk("Привет", "У меня сегодня хорошая новость, меня повысили");

        Assert.DoesNotContain("самое тяжёлое", chat[1].Text);
        Assert.Contains("Здорово", chat[1].Text + chat[1].Reply.State.Emotion, StringComparison.Ordinal);
        Assert.False(chat[1].AsksForScale);
    }

    [Fact]
    public void SayingYouAreCopingNormallyIsNotMisreadAsAQuestionAboutNormality()
    {
        List<Turn> chat = Talk("Я нормально справляюсь с тревогой, но к вечеру устаю");

        Assert.Equal(CompanionEmotion.Anxiety.ToString(), chat[0].Reply.State.Emotion);
        Assert.DoesNotContain("обычная человеческая реакция", chat[0].Text);
        Assert.DoesNotContain("сломан", chat[0].Text);
    }

    [Theory]
    [InlineData(false, "Ты меня не понимаешь, я сильно тревожусь из-за разговора с начальником", "не попал", "тревож")]
    [InlineData(true, "You don't understand me, I'm still anxious about talking to my manager", "missed what you needed", "worries you")]
    public void AComplaintThatAlsoNamesTheProblemGetsAContextualReplyAndAnAcknowledgedRepair(bool english, string message, string repair, string contextualPhrase)
    {
        List<Turn> chat = Talk(english, message);

        Assert.Equal(CompanionEmotion.Anxiety.ToString(), chat[0].Reply.State.Emotion);
        Assert.Contains(chat[0].User, chat[0].Reply.State.RecentTexts);
        Assert.Contains(contextualPhrase, chat[0].Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(repair, chat[0].Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Что было бы полезнее сейчас", chat[0].Text);
    }

    [Fact]
    public void AnEnglishAchievementIsCelebratedToo()
    {
        List<Turn> chat = Talk(true, "I got promoted today!");

        Assert.DoesNotContain("hardest", chat[0].Text);
        Assert.Matches("(?i)congratulations|great|glad|news", chat[0].Text);
    }

    [Fact]
    public void ARefusalToTalkIsRespectedAndNotMistakenForExhaustion()
    {
        List<Turn> chat = Talk("Привет", "Устала от всех", "Нет, не хочу ничего обсуждать");

        Assert.Contains("не будем", chat[2].Text);
        Assert.DoesNotContain("усталость", chat[2].Text);
        Assert.False(chat[2].AsksForScale);
    }

    [Theory]
    [InlineData("Сколько стоит это приложение?", "оплат")]
    [InlineData("Где хранятся мои данные?", "телефон")]
    [InlineData("Нужен ли интернет?", "без интернета")]
    [InlineData("Кто тебя создал?", "разработчик")]
    public void AQuestionAboutTheAppIsAnsweredNotTreatedAsAStory(string question, string expected)
    {
        List<Turn> chat = Talk(question);

        Assert.Contains(expected, chat[0].Text);
        Assert.DoesNotContain("самое тяжёлое", chat[0].Text);
    }

    [Fact]
    public void ThePriceQuestionNeverClaimsAPrice()
    {
        string answer = Talk("Сколько стоит это приложение?")[0].Text;

        Assert.DoesNotContain("бесплатн", answer);
        Assert.DoesNotContain("₽", answer);
        Assert.DoesNotContain("руб", answer);
    }

    [Fact]
    public void SomethingRealSaidWhileTheScaleWasOpenIsAnsweredNotMetWithTheScaleHelp()
    {
        List<Turn> chat = Talk("Я поссорилась с мужем, он сказал, что я истеричка", "Мне обидно и я злюсь", "Не знаю, может он прав");

        Assert.True(chat[1].AsksForScale);
        Assert.DoesNotContain("Достаточно примерно", chat[2].Text);
    }

    [Fact]
    public void AShortDontKnowWhileTheScaleIsOpenStillGetsTheScaleHelp()
    {
        List<Turn> chat = Talk("Мне очень тревожно", "Это из-за работы", "Не знаю");

        Assert.True(chat[1].AsksForScale);
        Assert.True(chat[2].AsksForScale);
        Assert.Contains("Достаточно примерно", chat[2].Text);
    }

    [Theory]
    [InlineData(false, "Меня уволили сегодня", "Не знаю", "оставить этот вопрос")]
    [InlineData(true, "I lost my job today", "I don't know", "leave that question aside")]
    public void DontKnowAfterASpecificQuestionGetsALowPressurePivot(bool english, string story, string answer, string expected)
    {
        List<Turn> chat = Talk(english, story, answer);

        Assert.Contains(expected, chat[1].Text, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(chat[1].Reply.QuickReplies);
        Assert.False(chat[1].Reply.State.QuestionPending);
        Assert.DoesNotContain("что из этого ближе", chat[1].Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("which of these is closest", chat[1].Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WhoIsMentionedFirstDecidesTheTheme()
    {
        List<Turn> chat = Talk("Дети целый день на мне, муж на работе, я не успеваю ничего, хочется выть");

        Assert.Equal(CompanionTheme.Family.ToString(), chat[0].Reply.State.Theme);
    }

    [Theory]
    [InlineData("На работе меня тревожит предстоящий разговор с начальником.", "Anxiety", "Work", "работой")]
    [InlineData("После расставания с партнёром мне очень грустно.", "Sadness", "Relationships", "отношениями")]
    [InlineData("Ухаживаю за мамой после операции, совсем вымоталась.", "Exhaustion", "Family", "семьёй")]
    [InlineData("Жду результаты обследования, мне тревожно.", "Anxiety", "Health", "здоровьем")]
    [InlineData("Не знаю, хватит ли денег на аренду до зарплаты, тревожно.", "Anxiety", "Money", "деньгами")]
    [InlineData("Перед экзаменом мне тревожно, боюсь провалиться.", "Anxiety", "Study", "учёбой")]
    public void Different_life_topics_keep_their_context_in_the_reply(string message, string emotion, string theme, string reflectedTheme)
    {
        Turn turn = Talk(message)[0];

        Assert.Equal(emotion, turn.Reply.State.Emotion);
        Assert.Equal(theme, turn.Reply.State.Theme);
        Assert.Contains(reflectedTheme, turn.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_new_life_topic_can_enter_the_conversation_without_losing_the_next_context()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за разговора с начальником.",
            "А ещё завтра экзамен, боюсь, что не справлюсь.");

        Assert.Equal(CompanionTheme.Work.ToString(), chat[0].Reply.State.Theme);
        Assert.Equal(CompanionTheme.Study.ToString(), chat[1].Reply.State.Theme);
        Assert.Equal(CompanionEmotion.Anxiety.ToString(), chat[1].Reply.State.Emotion);
    }

    [Fact]
    public void PanicIsNotSaidTwiceInOneReply()
    {
        List<Turn> chat = Talk("Сердце колотится и руки трясутся");

        string text = chat[0].Text;
        int first = text.IndexOf("поможем телу успокоиться", StringComparison.Ordinal);
        Assert.True(first >= 0);
        Assert.Equal(-1, text.IndexOf("поможем телу успокоиться", first + 5, StringComparison.Ordinal));
    }

    [Fact]
    public void ShakingBeforeASpeechIsAnxietyNotAPanicAttack()
    {
        List<Turn> chat = Talk("Завтра выступление перед всем отделом, меня трясёт");

        Assert.Equal(CompanionEmotion.Anxiety.ToString(), chat[0].Reply.State.Emotion);
        Assert.False(chat[0].OffersPractice);
    }

    [Fact]
    public void AGreetingDoesNotBringTheFirstPracticeOfferCloser()
    {
        List<Turn> chat = Talk("Привет", "Мне тревожно из-за работы", "Начальник давит на меня");

        Assert.False(chat[1].OffersPractice);
        Assert.False(chat[2].OffersPractice, chat[2].Text);
    }

    [Theory]
    [InlineData("Меня бросил парень после трёх лет", "Sadness")]
    [InlineData("Меня сократили на работе", "Anxiety")]
    [InlineData("Мне поставили диагноз, жду результатов анализов", "Anxiety")]
    [InlineData("Я неудачница, ничего у меня не получается", "Sadness")]
    [InlineData("Начальник опять накричал при всех", "Resentment")]
    public void LifeEventsAreHeardAsTheFeelingTheyUsuallyBring(string message, string expectedEmotion)
    {
        List<Turn> chat = Talk(message);

        Assert.Equal(expectedEmotion, chat[0].Reply.State.Emotion);
        Assert.DoesNotContain("самое тяжёлое", chat[0].Text);
    }

    [Fact]
    public void AJokeRequestIsAnsweredHonestlyAndVaries()
    {
        List<Turn> chat = Talk("Расскажи анекдот", "А ты умеешь шутить?", "Знаешь анекдот?");

        Assert.All(chat, t => Assert.Contains("цитат", t.Text));
        Assert.True(chat.Select(t => t.Text).Distinct().Count() >= 2);
    }

    [Fact]
    public void BoredomIsMetWithCompanyNotWithAnInterrogation()
    {
        List<Turn> chat = Talk("Мне скучно");

        Assert.Contains("поговорить", chat[0].Text);
        Assert.DoesNotContain("самое тяжёлое", chat[0].Text);
    }

    [Fact]
    public void NoPracticesMeansNoUnpromptedOffersAfterwards()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Начальник давит на меня", "7", "не хочу делать никакие практики", "Он опять придрался к отчёту", "Я не знаю как с ним говорить", "Это продолжается каждый день");

        Assert.Contains("без практик", chat[3].Text);
        Assert.All(chat.Skip(3), t => Assert.False(t.OffersPractice, t.Text));
    }

    [Fact]
    public void AnExplicitAdviceRequestCanOfferAPracticeAfterDecliningThem()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Начальник давит на меня", "не хочу никаких практик", "Всё-таки что мне делать? Дай совет");

        Assert.True(chat[3].OffersPractice, chat[3].Text);
    }

    [Fact]
    public void AdviceRequestAtTheEndOfAStoryIsNotLostBecauseTheStoryIsLong()
    {
        List<Turn> chat = Talk("Начальник опять накричал на меня при коллегах. Подскажите, как мне быть?");

        Assert.Equal(CompanionPerson.Boss.ToString(), chat[0].Reply.State.Person);
        Assert.True(chat[0].OffersPractice, chat[0].Text);
        Assert.DoesNotContain("не могу решить за вас", chat[0].Text);
    }

    [Fact]
    public void AQuotedQuestionInsideAnEmotionalStoryDoesNotTriggerAdvice()
    {
        List<Turn> chat = Talk("My manager asked me, ‘What should I do?’ and I feel anxious about the project");

        Assert.Equal(CompanionEmotion.Anxiety.ToString(), chat[0].Reply.State.Emotion);
        Assert.False(chat[0].OffersPractice, chat[0].Text);
        Assert.True(chat[0].Reply.State.QuestionPending);
    }

    [Fact]
    public void AFirstTurnRequestForAdviceInvitesContextInsteadOfGuessingAFeeling()
    {
        List<Turn> chat = Talk("Не знаю, что делать");

        Assert.Contains("разобраться", chat[0].Text);
        Assert.Empty(chat[0].Reply.QuickReplies);
    }

    [Fact]
    public void LaterIsAcceptedWithoutPressure()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Начальник давит на меня", "потом");

        Assert.Contains("вернёмся", chat[2].Text);
        Assert.False(chat[2].OffersPractice);
    }

    [Fact]
    public void SayingYesRightAfterAnOfferStartsThatPractice()
    {
        CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english: false, new Random(11), new FixedTime(new DateTime(2026, 10, 6, 12, 0, 0, DateTimeKind.Utc)));
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
        CompanionReply offer = dialogue.Respond(state, new CompanionInput.FreeText("Сердце колотится и руки трясутся"));
        Assert.NotNull(offer.State.OfferedPrimary);

        CompanionReply accepted = dialogue.Respond(offer.State, new CompanionInput.FreeText("Ладно, давай попробуем"));

        Assert.Equal(DialogueActionKind.StartTechnique, accepted.Action?.Kind);
        Assert.Equal(offer.State.OfferedPrimary, accepted.Action?.TechniqueId?.ToString());
    }

    [Fact]
    public void AskingForSomethingElseAfterAnOfferShowsTheOtherPractice()
    {
        CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), english: false, new Random(11), new FixedTime(new DateTime(2026, 10, 6, 12, 0, 0, DateTimeKind.Utc)));
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
        CompanionReply offer = dialogue.Respond(state, new CompanionInput.FreeText("Сердце колотится и руки трясутся"));

        CompanionReply other = dialogue.Respond(offer.State, new CompanionInput.FreeText("А есть что-то другое?"));

        Assert.Contains(other.QuickReplies, q => q.Kind == ChatQuickReplyKinds.Practice && q.Payload == offer.State.OfferedAlternative);
    }

    [Fact]
    public void ALongLastingLowMoodGetsOneCalmWordAboutTalkingToAProfessional()
    {
        List<Turn> chat = Talk("Мне грустно и ничего не радует", "Это уже месяц", "Совсем нет желания что-то делать", "Каждый день одно и то же");

        int notes = chat.Count(t => t.Text.Contains("врачом или психологом", StringComparison.Ordinal));
        Assert.Equal(1, notes);
    }

    [Fact]
    public void LetUsTalkTomorrowIsAFarewellNotAnEmotion()
    {
        List<Turn> chat = Talk("Мне не с кем поговорить", "Давай завтра ещё поговорим");

        Assert.Contains("Берегите себя", chat[1].Text);
        Assert.False(chat[1].AsksForScale);
    }

    [Fact]
    public void EnglishGriefAndDecliningAreHandledToo()
    {
        List<Turn> grief = Talk(true, "My grandmother passed away last week");
        Assert.Contains("sorry", grief[0].Text);
        Assert.False(grief[0].AsksForScale);

        List<Turn> decline = Talk(true, "I feel anxious about work", "My boss is pushing me", "I do not want any practices");
        Assert.Contains("no practices", decline[2].Text);
    }

    [Theory]
    [InlineData("прив")]
    [InlineData("здрасьте")]
    public void InformalGreetingsAreGreetings(string hello)
    {
        List<Turn> chat = Talk(hello);

        Assert.DoesNotContain("не хватает слов", chat[0].Text);
        Assert.Matches("(?i)здравствуйте|добр|привет", chat[0].Text);
    }

    [Fact]
    public void AMessageWithoutAFeelingDoesNotFlipTheKnownFeeling()
    {
        List<Turn> chat = Talk("все достали", "хочется закрыться и ни с кем не общаться", "не знаю зачем я это пишу");

        Assert.Equal(chat[1].Reply.State.Emotion, chat[2].Reply.State.Emotion);
        Assert.DoesNotContain("на первый план", chat[2].Text);
    }

    [Fact]
    public void WhatIsAPanicAttackIsAnExplanationNotAnEmergency()
    {
        List<Turn> chat = Talk("А паническая атака это что?");

        Assert.Contains("внезапный всплеск", chat[0].Text);
        Assert.False(chat[0].OffersPractice);
    }

    // ----- the case card, the goal of the talk, and answers read against the question asked -----

    [Fact]
    public void ASituationIsAnsweredWithItsOwnReflectionAndQuestion()
    {
        List<Turn> chat = Talk("Муж вчера накричал на меня, мне очень обидно");

        Assert.Equal("Conflict", chat[0].Reply.State.Event);
        Assert.Contains("Ссора с близким", chat[0].Text);
        Assert.Contains("впервые или такое повторяется", chat[0].Reply.Messages[^1]);
    }

    [Fact]
    public void AClashWithABossIsNotCalledAQuarrelWithSomeoneClose()
    {
        List<Turn> chat = Talk("Начальник накричал на меня на планёрке, мне очень обидно", "уже не первый раз");

        Assert.Equal("Conflict", chat[0].Reply.State.Event);
        Assert.DoesNotContain("близк", chat[0].Text + chat[1].Text);
        Assert.Contains("с руководителем или коллегой", chat[0].Text);
    }

    [Fact]
    public void YesToASituationQuestionGetsAFollowUpThatFitsIt()
    {
        List<Turn> chat = Talk("Муж мне изменил, я в шоке", "да");

        Assert.Contains("Как он отреагировал", chat[1].Text);
        Assert.DoesNotContain("главное", chat[1].Text);
    }

    [Fact]
    public void RepeatingAQuestionKeepsItsContextForTheAnswer()
    {
        List<Turn> chat = Talk(
            "Муж вчера накричал на меня, мне очень обидно",
            "Не поняла",
            "Уже не первый раз");

        Assert.Contains(chat[0].Reply.Messages[^1], chat[1].Text);
        Assert.Contains("Что обычно запускает такие ссоры?", chat[2].Text);
        Assert.DoesNotContain("что из этого ближе", chat[2].Text);
    }

    [Fact]
    public void AnUnclearMessageDoesNotDiscardTheQuestionBeingAnswered()
    {
        List<Turn> chat = Talk(
            "Муж вчера накричал на меня, мне очень обидно",
            "asdfgh",
            "Уже не первый раз");

        Assert.Contains("случайным", chat[1].Text);
        Assert.False(chat[1].Reply.State.QuestionPending);
        Assert.Contains("Что обычно запускает такие ссоры?", chat[2].Text);
    }

    [Fact]
    public void YesToWhetherThereIsSomeoneCloseIsAnsweredAboutThatPerson()
    {
        List<Turn> chat = Talk("Мне очень одиноко, никто не звонит и не пишет", "да");

        Assert.Equal("support", chat[0].Reply.State.LastQuestionId ?? "support");
        Assert.Contains("кто-то рядом", chat[1].Text);
    }

    [Fact]
    public void WhenTheMessageSaysWhenItStartedThatIsNotAskedAgain()
    {
        List<Turn> chat = Talk("Мне грустно уже месяц, ничего не радует");

        Assert.DoesNotContain("Когда это началось", chat[0].Text);
    }

    [Fact]
    public void ThisWeekIsNotALongLastingProblem()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Боюсь, что меня сократят на этой неделе");

        Assert.DoesNotContain("врачом или психологом", chat[1].Text);
    }

    [Fact]
    public void AfterAFewMessagesTheCompanionAsksWhatThePersonNeeds()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Боюсь, что меня сократят на этой неделе", "Постоянно об этом думаю");

        Assert.Equal(["goal:vent", "goal:understand", "goal:calm"], chat[2].Reply.QuickReplies.Select(q => q.Payload));
        Assert.False(chat[2].OffersPractice);
    }

    [Fact]
    public void SomeoneWhoWantsToVentIsNotOfferedPracticesOrAScale()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за работы",
            "Боюсь, что меня сократят на этой неделе",
            "Постоянно об этом думаю",
            "просто выговориться",
            "Вчера он снова при всех сказал, что я всё делаю медленно",
            "Мне кажется, меня здесь не ценят",
            "Я уже не знаю, как с этим жить",
            "Особенно тяжело по утрам");

        Assert.Equal("vent", chat[3].Reply.State.Goal);
        Assert.Contains("просто слушаю", chat[3].Text);
        Assert.All(chat.Skip(3), t =>
        {
            Assert.False(t.OffersPractice, t.Text);
            Assert.False(t.AsksForScale, t.Text);
        });
    }

    [Fact]
    public void SomeoneWhoWantsToVentCanStillAskForAdviceDirectly()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за работы",
            "Боюсь, что меня сократят на этой неделе",
            "Постоянно об этом думаю",
            "просто выговориться",
            "Всё-таки скажи, что мне делать");

        Assert.Equal("vent", chat[3].Reply.State.Goal);
        Assert.True(chat[4].OffersPractice, chat[4].Text);
    }

    [Theory]
    [InlineData(false, "Не говори мне, что делать")]
    [InlineData(false, "Не знаю, что делать")]
    [InlineData(true, "Don't tell me what to do")]
    [InlineData(true, "I don't know what to do")]
    public void AListeningPreferenceIsNotOverriddenByWordsThatLookLikeAnAdviceRequest(bool english, string message)
    {
        List<Turn> chat = english
            ? Talk(true, "I feel anxious about work", "I'm afraid I might lose my job", "I keep thinking about it", "just talk", message)
            : Talk("Мне тревожно из-за работы", "Боюсь, что меня сократят на этой неделе", "Постоянно об этом думаю", "просто выговориться", message);

        Assert.Equal("vent", chat[^1].Reply.State.Goal);
        Assert.NotEmpty(chat[^1].Reply.Messages);
        Assert.False(chat[^1].OffersPractice, chat[^1].Text);
    }

    [Fact]
    public void SomeoneWhoWantsToCalmDownIsOfferedAPracticeAtOnce()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Боюсь, что меня сократят на этой неделе", "Постоянно об этом думаю", "хочу успокоиться");

        Assert.Equal("calm", chat[3].Reply.State.Goal);
        Assert.True(chat[3].OffersPractice);
    }

    [Fact]
    public void SomeoneWhoWantsToSortItOutIsAskedTargetedQuestions()
    {
        List<Turn> chat = Talk("Мне тревожно из-за работы", "Боюсь, что меня сократят на этой неделе", "Постоянно об этом думаю", "хочу разобраться");

        Assert.Equal("understand", chat[3].Reply.State.Goal);
        Assert.EndsWith("?", chat[3].Reply.Messages[^1]);
        Assert.False(chat[3].OffersPractice);
    }

    [Fact]
    public void TheChosenGoalSurvivesSavingTheState()
    {
        CompanionState state = new() { Event = "Breakup", Goal = "vent", GoalAsked = true, LastQuestionId = "goal" };

        CompanionState restored = CompanionState.Deserialize(state.Serialize());

        Assert.Equal(("Breakup", "vent", true, "goal"), (restored.Event, restored.Goal, restored.GoalAsked, restored.LastQuestionId));
    }

    [Fact]
    public void YesToAQuestionWithAChoiceAsksForTheChoice()
    {
        List<Turn> chat = Talk("Меня уволили сегодня", "да");

        Assert.Contains("Уточню", chat[1].Text);
        Assert.Contains("деньги, будущее", chat[1].Text);
    }

    [Fact]
    public void AWishToSortItOutIsHeardBeforeTheGoalQuestionIsAsked()
    {
        List<Turn> chat = Talk("Поругалась с мамой, она сказала что я неблагодарная", "хочу разобраться");

        Assert.Equal("understand", chat[1].Reply.State.Goal);
        Assert.DoesNotContain("выговориться, разобраться или успокоиться", chat[1].Text);
    }

    [Fact]
    public void WishingToBeListenedToIsVenting()
    {
        List<Turn> chat = Talk("Меня уволили сегодня", "просто хочу чтоб кто-то выслушал");

        Assert.Equal("vent", chat[1].Reply.State.Goal);
    }

    [Fact]
    public void AFirstTurnRequestToCalmDownGetsARelevantPractice()
    {
        List<Turn> chat = Talk("Хочу успокоиться перед разговором с начальником");

        Assert.Equal("calm", chat[0].Reply.State.Goal);
        Assert.True(chat[0].OffersPractice, chat[0].Text);
    }

    [Theory]
    [InlineData(false, "Меня тревожит, что сын боится идти в школу", "Хочу понять, как успокоить сына перед уроками")]
    [InlineData(true, "I'm worried because my son is afraid of school", "I want to understand how to calm my son before class")]
    public void ARequestToUnderstandHowToCalmSomeoneElseIsNotTreatedAsSelfCalming(bool english, string first, string second)
    {
        List<Turn> chat = Talk(english, first, second);

        Assert.Equal("understand", chat[1].Reply.State.Goal);
        Assert.False(chat[1].OffersPractice, chat[1].Text);
    }

    [Fact]
    public void ARequestToListenWinsOverANegatedWishToCalmDown()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за работы",
            "Боюсь, что меня сократят",
            "Не хочу успокаиваться — просто выслушай меня");

        Assert.Equal("vent", chat[^1].Reply.State.Goal);
        Assert.False(chat[^1].OffersPractice, chat[^1].Text);
        Assert.DoesNotContain("?", chat[^1].Text);
    }

    [Fact]
    public void ThePersonCanChangeFromVentingToUnderstandingMidConversation()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за работы",
            "Боюсь, что меня сократят",
            "Постоянно думаю о последствиях",
            "просто выговориться",
            "Теперь всё-таки хочу разобраться, что делать");

        Assert.Equal("understand", chat[^1].Reply.State.Goal);
        Assert.False(chat[^1].OffersPractice, chat[^1].Text);
        Assert.EndsWith("?", chat[^1].Reply.Messages[^1]);
    }

    [Fact]
    public void GoalShiftStillWorksWhenTheRejectedGoalIsNegated()
    {
        List<Turn> chat = Talk(
            "Мне тревожно из-за работы",
            "Боюсь, что меня сократят",
            "Постоянно думаю о последствиях",
            "просто выговориться",
            "Не хочу успокаиваться, хочу разобраться, что делать");

        Assert.Equal("understand", chat[^1].Reply.State.Goal);
        Assert.False(chat[^1].OffersPractice, chat[^1].Text);
    }

    [Fact]
    public void AListeningReplyVariesWithoutTurningIntoAQuestion()
    {
        string Reply(int seed)
        {
            CompanionDialogue dialogue = new(
                new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false, new Random(seed));
            CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
            CompanionReply reply = dialogue.Respond(state, new CompanionInput.FreeText("Просто послушай меня"));
            return string.Join(" ", reply.Messages);
        }

        string[] replies = Enumerable.Range(1, 8).Select(Reply).Distinct().ToArray();

        Assert.True(replies.Length > 1, string.Join(" || ", replies));
        Assert.All(replies, text => Assert.DoesNotContain("?", text));
    }

    [Fact]
    public void AnEnglishRequestToBeHeardIsAcceptedOnTheOpeningTurn()
    {
        List<Turn> chat = Talk(true, "Just listen to me for a moment");

        Assert.Equal("vent", chat[0].Reply.State.Goal);
        Assert.False(chat[0].OffersPractice, chat[0].Text);
        Assert.DoesNotContain("?", chat[0].Text);
    }

    [Fact]
    public void CrisisRouteStillTakesPriorityAfterThePersonChoosesToVent()
    {
        CompanionDialogue dialogue = new(new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false, new Random(11));
        CompanionState state = dialogue.Open(new CompanionState(), previous: null).State;
        state = dialogue.Respond(state, new CompanionInput.QuickReply(CompanionCaseContent.GoalChips(false)[0])).State;

        CompanionReply crisis = dialogue.Respond(state, new CompanionInput.FreeText("Я не хочу больше жить"));

        Assert.Equal(DialogueActionKind.OpenCrisisHub, crisis.Action?.Kind);
        Assert.Empty(crisis.QuickReplies);
    }

    [Fact]
    public void ADecisionToActIsBackedNotAnsweredWithAPractice()
    {
        List<Turn> chat = Talk("Поругалась с мамой, она сказала что я неблагодарная", "мне обидно", "наверное, поговорю с ней");

        Assert.Contains("настоящий шаг", chat[2].Text);
        Assert.False(chat[2].OffersPractice);
    }

    [Fact]
    public void FeelingsWithinOneStoryAreNotAnnouncedAsAShift()
    {
        List<Turn> chat = Talk("Меня бросил парень после трёх лет", "я постоянно думаю что сделала не так", "мне пусто");

        Assert.All(chat, t => Assert.DoesNotContain("на первый план", t.Text));
    }

    [Fact]
    public void AcknowledgementsBelongToWhatHappenedNotToEverything()
    {
        List<Turn> chat = Talk("Меня бросил парень после трёх лет", "мы жили вместе", "каждый вечер вспоминаю");

        string said = string.Join(" ", chat.Skip(1).Select(t => t.Text));
        Assert.Matches("Расставание переворачивает|После такого трудно", said);
    }

    [Theory]
    [InlineData("да, это уже не первый раз")]
    [InlineData("такое уже было")]
    [InlineData("со мной это случалось раньше")]
    [InlineData("уже второй раз")]
    [InlineData("пару раз такое было")]
    [InlineData("This has happened before")]
    [InlineData("It happened twice")]
    public void ARepeatedEventAnswersTheQuestionAboutRepetition(string answer)
    {
        List<Turn> chat = Talk("Поругалась с мамой, она сказала что я неблагодарная", answer);

        Assert.Contains("запускает такие ссоры", chat[1].Text);
    }

    [Theory]
    [InlineData("это впервые")]
    [InlineData("это не повторяется")]
    [InlineData("Такого раньше не случалось")]
    [InlineData("Такое не случалось раньше")]
    [InlineData("This has not happened before")]
    [InlineData("It never happened before")]
    public void AFirstTimeOrExplicitlyNonRepeatedEventGetsTheFirstTimeFollowUp(string answer)
    {
        List<Turn> chat = Talk("Поругалась с мамой, она сказала что я неблагодарная", answer);

        Assert.Contains("это было неожиданно", chat[1].Text);
        Assert.DoesNotContain("запускают такие ссоры", chat[1].Text);
    }

    [Theory]
    [InlineData("уже давно")]
    [InlineData("почти год")]
    [InlineData("полгода")]
    [InlineData("for a year")]
    public void LongLastingSleeplessnessAnswersTheQuestionAboutHowLongItHasBeenBad(string answer)
    {
        List<Turn> chat = Talk("Не могу уснуть, лежу до утра", answer);

        Assert.Contains("обсудить с врачом", chat[1].Text);
    }

    [Theory]
    [InlineData("не так давно")]
    [InlineData("не очень давно")]
    [InlineData("Not long ago")]
    [InlineData("Not too long ago")]
    public void ARecentOnsetIsNotMistakenForLongLastingSleeplessness(string answer)
    {
        List<Turn> chat = Talk("Не могу уснуть, лежу до утра", answer);

        Assert.DoesNotContain("обсудить с врачом", chat[1].Text);
    }

    [Fact]
    public void AFollowUpDoesNotReadTheNextAnswerAsAnotherAnswerToTheOriginalQuestion()
    {
        List<Turn> chat = TalkRestored(false, "Не могу уснуть, лежу до утра", "Вчера", "Не знаю");

        Assert.Contains("Что крутится в голове перед сном?", chat[1].Text);
        Assert.DoesNotContain("Что вы замечаете, когда пытаетесь уснуть?", chat[2].Text);
    }

    [Theory]
    [InlineData(false, "Поругалась с мамой, она сказала что я неблагодарная", "Не помню", "Что в этой ссоре сейчас больше всего задевает?")]
    [InlineData(true, "I argued with my mom. I'm furious.", "I'm not sure", "What part of the argument is still bothering you?")]
    [InlineData(false, "Не могу уснуть, лежу до утра", "Не знаю", "Что вы замечаете, когда пытаетесь уснуть?")]
    [InlineData(true, "I can't fall asleep. I'm worried.", "I don't remember", "What do you notice when you try to fall asleep?")]
    public void UncertaintyMovesTheConversationForwardWithoutInventingAnAnswer(
        bool english, string situation, string answer, string nextQuestion)
    {
        List<Turn> chat = TalkRestored(english, situation, answer);

        Assert.True(chat[^1].Text.Contains(nextQuestion, StringComparison.Ordinal), string.Join(" | ", chat.Select(turn => turn.Text)));
        Assert.False(chat[^1].OffersPractice);
    }

    [Fact]
    public void WhatSomeoneSaidIsGivenBackInTheirOwnWords()
    {
        List<Turn> chat = Talk("Поругалась с мамой, она назвала меня неблагодарной");

        Assert.Contains("неблагодарной", chat[0].Text);
        Assert.Matches("«неблагодарной»", chat[0].Text);
    }

    [Fact]
    public void ALongHeavyMessageIsMetWithCompanyEveryOtherTime()
    {
        string story = "Я уже очень давно чувствую, что мне тяжело на работе, начальник постоянно давит, коллеги ничего не замечают, дома тоже нет сил, и мне кажется, что я просто не справляюсь со всем этим";
        List<Turn> chat = Talk("Мне тревожно из-за работы", story, story, story, story, story, story);

        Assert.True(chat.Skip(1).Any(t => !t.Reply.Messages[^1].EndsWith('?')), string.Join(" || ", chat.Select(t => t.Text)));
    }

    [Fact]
    public void TheFirstRatingIsComparedWithTheEndOfTheLastChat()
    {
        CompanionDialogue dialogue = new(
            new LexiconSituationAnalyzer(), new KeywordCrisisDetector(), false, new Random(11),
            new FixedTime(new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc)), emotionGuesser: EmotionGuesser.Bundled);
        ChatSessionDTO last = new() { Title = "Работа", UpdatedAt = new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), Emotion = "Anxiety", LastIntensity = 8, MessageCount = 6 };
        CompanionState state = dialogue.Open(new CompanionState(), last).State;
        Assert.Equal(8, state.PreviousIntensity);

        CompanionReply reply = dialogue.Respond(state, new CompanionInput.FreeText("Мне тревожно из-за работы"));
        reply = dialogue.Respond(reply.State, new CompanionInput.FreeText("Опять много задач и дедлайны"));
        reply = dialogue.Respond(reply.State, new CompanionInput.QuickReply(new ChatQuickReply(ChatQuickReplyKinds.Rating, "5", "5")));

        Assert.Contains("В прошлый раз вы оценивали напряжение в 8, сейчас 5", string.Join(" ", reply.Messages));
    }
}
