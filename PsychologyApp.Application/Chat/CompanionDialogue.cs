using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.Models;

namespace PsychologyApp.Application.Chat;

public abstract record CompanionInput
{
    public sealed record FreeText(string Value) : CompanionInput;

    public sealed record QuickReply(ChatQuickReply Reply) : CompanionInput;

    public sealed record ThoughtRecord(string Situation, string Conclusion, string? LaterEvent, string? LaterConclusion) : CompanionInput
    {
        public string Format(bool english)
        {
            List<string> lines =
            [
                $"{(english ? "Situation" : "Ситуация")}: {Situation}",
                $"{(english ? "Original conclusion" : "Первый вывод")}: {Conclusion}"
            ];
            if (!string.IsNullOrWhiteSpace(LaterEvent))
            {
                lines.Add($"{(english ? "What happened next" : "Что произошло после")}: {LaterEvent}");
            }
            if (!string.IsNullOrWhiteSpace(LaterConclusion))
            {
                lines.Add($"{(english ? "Later reflection" : "Что изменилось в выводе")}: {LaterConclusion}");
            }
            return string.Join("\n\n", lines);
        }
    }
}

/// <param name="Messages">Companion messages to append, in order. Quick replies belong to the last one.</param>
/// <param name="Action">Something the UI must do after showing the messages (open a practice, open the crisis hub).</param>
/// <param name="State">The state to persist for the next turn.</param>
/// <param name="Emotion">Recognised state after this turn.</param>
public sealed record CompanionReply(
    IReadOnlyList<string> Messages,
    IReadOnlyList<ChatQuickReply> QuickReplies,
    DialogueAction? Action,
    CompanionState State,
    CompanionEmotion Emotion,
    CompanionTheme? Theme)
{
    public static CompanionReply Empty(CompanionState state) => new([], [], null, state, CompanionEmotion.Unknown, null);
}

/// <summary>
/// The messenger companion. A deterministic dialogue manager that behaves like an attentive listener:
/// it recognises what the person is doing (greeting, thanking, refusing to talk, asking for advice, asking who it is),
/// quotes their own words back, notices who the story is about and mixed feelings, asks one fitting question at a time,
/// measures tension on 0..10, summarises now and then, returns to the first thing they said and offers a practice when it makes sense.
/// Every decision is derived from <see cref="CompanionState"/> plus the new input, so a chat resumes after a restart and behaviour is testable.
/// Its decisions follow the explicit companion state and the reviewed dialogue rules.
/// </summary>
public sealed partial class CompanionDialogue(
    ISituationAnalyzer analyzer,
    ICrisisDetector crisisDetector,
    bool english,
    Random? random = null,
    TimeProvider? time = null,
    IReadOnlyList<QuotSeed>? quotes = null,
    MoodEntryDTO? todayLowMood = null,
    TestResultDTO? recentStressTest = null,
    IEmotionGuesser? emotionGuesser = null,
    int recentHeavyChats = 0,
    IReadOnlySet<string>? recentlyTakenTests = null,
    IReadOnlyDictionary<string, int>? earlierTopicChats = null,
    IReadOnlyDictionary<TechniqueId, int>? techniqueTryCounts = null)
{
    private static readonly TimeSpan CrisisContinuationWindow = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan PracticeBaselineWindow = TimeSpan.FromMinutes(2);
    private const string PlanQuestionId = "saved-plan";
    private const string PlanResultQuestionId = "saved-plan-result";

    private static bool RequestsPlan(string request) =>
        request is "напомни мой план" or "что я планировал" or "что я планировала" or "напомни мой шаг"
            or "remind me of my plan" or "what was my plan" or "what was my next step";

    private static bool RequestsExperiment(string request) =>
        request is "проверить прогноз" or "хочу проверить прогноз" or "поведенческий эксперимент" or "test a prediction" or "behavioral experiment";

    internal static bool RequestsSavedStep(string text, bool hasPrediction)
    {
        string request = UtteranceText.Normalize(text);
        return RequestsPlan(request) || (hasPrediction && RequestsExperiment(request));
    }

    private CompanionReply RecallPlan(CompanionState state, string plan)
    {
        if (state.EventCheckIn)
        {
            string question = english ? $"You asked me to check back about “{plan}”. How did it go?"
                : $"Вы просили вернуться к теме «{plan}». Как всё прошло?";
            return WithPending(Reply([question],
                [new ChatQuickReply(ChatQuickReplyKinds.Act, english ? "Drop this topic" : "Закрыть тему", "event:drop")],
                state with { LastQuestionId = PlanQuestionId }, CompanionEmotion.Unknown, null));
        }

        string prompt = state is { Prediction: { } prediction, PredictionRating: >= 0 and <= 10 }
            ? english
                ? $"You expected “{prediction}” ({state.PredictionRating}/10). Did you try the step “{plan}”?"
                : $"Ваш прогноз — «{prediction}» (уверенность {state.PredictionRating}/10). Удалось сделать шаг «{plan}»?"
            : CompanionProtocolContent.PlanQuestion(plan, english);
        return WithPending(new CompanionReply(
            [prompt],
            CompanionProtocolContent.PlanChips(english),
            null,
            state with { LastQuestionId = PlanQuestionId, PlanEpisodeTurn = state.ActiveEpisodeTurn },
            CompanionEmotion.Unknown,
            null));
    }

    internal static CompanionState CloseStalePlanQuestion(CompanionState state)
    {
        CompanionState cleared = state with { OpenPlan = null, OpenPlanAt = null, PlanEpisodeTurn = null, Prediction = null, PredictionRating = null, EventCheckIn = false };
        return state.LastQuestionId == PlanQuestionId
            ? cleared with { LastQuestionId = null, LastQuestion = null, QuestionPending = false }
            : cleared;
    }
    private const string PracticeFeedbackQuestionId = "practice-feedback";
    private static readonly string[] TopicSwitchPhrases =
    [
        "давай поговорим о другом", "давайте поговорим о другом", "давай о другом", "давайте о другом",
        "давай сменим тему", "давайте сменим тему",
        "сменим тему", "другая тема", "можно сменить тему", "можно о другом", "хочу поговорить о другом",
        "а теперь хочу поговорить о", "а теперь хочу поговорить про",
        "теперь хочу поговорить о", "теперь хочу поговорить про",
        "let's talk about something else", "let’s talk about something else", "can we talk about something else",
        "let's change the subject", "let’s change the subject", "can we change the subject", "different topic", "new topic",
        "now i want to talk about", "and now i want to talk about"
    ];
    /// <summary>For each topic, how many earlier chats of the last month it came up in (<see cref="RecurringTopics"/>).</summary>
    private readonly IReadOnlyDictionary<string, int> _earlierTopicChats = earlierTopicChats ?? new Dictionary<string, int>();

    /// <summary>Earlier chats of the last two weeks that ended heavy (tension 7 or more): from the second one on, a questionnaire is suggested.</summary>
    private readonly int _recentHeavyChats = recentHeavyChats;

    /// <summary>Questionnaires taken in the last two weeks: these are not suggested again.</summary>
    private readonly IReadOnlySet<string> _recentlyTakenTests = recentlyTakenTests ?? new HashSet<string>();

    /// <summary>How often each practice was started from a chat; used only to balance equally suitable suggestions.</summary>
    private readonly IReadOnlyDictionary<TechniqueId, int> _techniqueTryCounts = techniqueTryCounts ?? new Dictionary<TechniqueId, int>();

    private const int HeavyChatsForTest = 2;
    private readonly Random _random = random ?? Random.Shared;
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly IReadOnlyList<QuotSeed> _quotes = quotes ?? [];

    /// <summary>Today's journal entry, when it was a low one (mood 1 or 2) — the greeting can gently pick up on it. Null on every ordinary day.</summary>
    private readonly MoodEntryDTO? _todayLowMood = todayLowMood;

    /// <summary>The person's most recent stress self-assessment, when it is recent enough to still be relevant, so an offered test
    /// mentions "you already have one from last week" instead of blindly suggesting a fresh one.</summary>
    private readonly TestResultDTO? _recentStressTest = recentStressTest;

    private const int HighTension = 8;
    private const int LowTension = 3;
    private const int RecapEveryTurns = 4;
    private const int MaxRedraws = 4;
    private const int RememberedReplies = 8;
    private const int RememberedPrefixLength = 80;
    private static readonly HashSet<string> ReplyStopWords = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "i", "me", "my", "you", "your", "we", "us", "our",
        "he", "him", "his", "she", "her", "they", "them", "their", "it", "its",
        "is", "are", "was", "were", "be", "been", "being", "do", "does", "did",
        "я", "ты", "вы", "он", "она", "оно", "мы", "они", "мне", "меня", "тебе",
        "тебя", "вам", "вас", "ему", "его", "ее", "её", "им", "их", "нас", "наш",
        "наша", "наше", "наши", "ваш", "ваша", "ваше", "ваши", "себя", "свой"
    };
    private static readonly HashSet<string> ReplyNegations = new(StringComparer.Ordinal)
    {
        "no", "not", "never", "neither", "nor", "without", "nobody", "nothing", "none",
        "don't", "doesn't", "didn't", "can't", "cannot", "couldn't", "shouldn't", "wouldn't",
        "won't", "isn't", "aren't", "wasn't", "weren't", "haven't", "hasn't", "hadn't",
        "не", "нет", "ни", "никогда", "никто", "ничего", "ничем", "ничему", "никак",
        "нигде", "никуда", "никакой", "никакого", "никакая", "никакие", "никаких", "нечего"
    };
    private const int LongMessageWords = 30;

    /// <summary>First messages of a new chat. With a previous chat on record the companion remembers it and asks how things are now.
    /// A low mood already logged in the journal today takes priority over both: no point asking how things are when the day already said so.</summary>
    public CompanionReply Open(CompanionState state, ChatSessionDTO? previous)
    {
        if (_todayLowMood is { } mood)
        {
            return WithPending(new CompanionReply(
                [CompanionSmallTalk.JournalReference(mood, english, _random)],
                [],
                null,
                state,
                CompanionEmotion.Unknown,
                null));
        }

        // A step decided on last time is asked about first: following up is what turns a talk into a change.
        if (state.OpenPlan is { } plan)
        {
            return RecallPlan(state, plan);
        }

        if (state.Reviews.FirstOrDefault() is { } recent && recent.Due(_time.GetUtcNow().UtcDateTime))
        {
            string title = CompanionContent.TechniqueTitle(recent.Practice, english);
            return WithPending(Reply([english ? $"Looking back on “{title}”, how do you feel compared with before the practice?"
                : $"Если вспомнить «{title}», как вы себя чувствуете сейчас по сравнению с тем, что было до практики?"],
                [Choice("later:1", "Легче", "Better"), Choice("later:0", "Без изменений", "Same"),
                 Choice("later:-1", "Стало хуже", "Worse"), Choice("later:skip", "Пропустить", "Skip")],
                state with { LastQuestionId = ReviewId(recent) }, CompanionEmotion.Unknown, null));
        }

        if (previous is { MessageCount: >= 2 } && !string.IsNullOrWhiteSpace(previous.Emotion) && previous.Emotion != nameof(CompanionEmotion.Unknown))
        {
            int days = (int)(_time.GetUtcNow().UtcDateTime - previous.UpdatedAt).TotalDays;
            return WithPending(new CompanionReply(
                [CompanionDialogueContent.ReturningGreeting(previous.Title, days, previous.LastIntensity, english)],
                CompanionDialogueContent.CheckInReplies(english),
                null,
                state with { PreviousIntensity = previous.LastIntensity },
                CompanionEmotion.Unknown,
                null));
        }

        return WithPending(new CompanionReply(
            [CompanionSmallTalk.FirstGreeting(Hour(), english, _random, state.UserName)],
            [],
            null,
            state,
            CompanionEmotion.Unknown,
            null));
    }

    /// <summary>
    /// One turn. If a reply would repeat something the companion said a moment ago, it is drawn again (a few times at most),
    /// so answers that have several wordings do not sound like a recording.
    /// </summary>
    public CompanionReply Respond(CompanionState state, CompanionInput input)
    {
        DateTime now = _time.GetUtcNow().UtcDateTime;
        if (IsCrisisInput(crisisDetector, english, input, state, now))
        {
            return CrisisReply(state, CrisisMessageFor(input, crisisDetector, english));
        }

        CompanionState clean = state with { NamePending = false, NewEventCheckIn = false, ImmediateEffect = null, LaterEffect = null };
        CompanionReply reply = Compute(clean, state.NamePending, input);
        for (int attempt = 0; attempt < MaxRedraws && RepeatsRecent(reply, state); attempt++)
        {
            reply = Compute(clean, state.NamePending, input);
        }

        // A rephrased prompt is still the same pending question, so keep its id for the person's answer.
        reply = ReviewReply(reply, state, input);
        bool repeatedQuestion = state.QuestionPending && state.LastQuestion is { } lastQuestion
            && reply.Messages.LastOrDefault()?.EndsWith(lastQuestion, StringComparison.Ordinal) == true;
        bool retryingAfterUnclearInput = state.QuestionPending && reply.State.UnclearStreak > state.UnclearStreak;
        bool rephrasedPrompt = !repeatedQuestion
            && state.LastQuestion is not null
            && input is CompanionInput.FreeText freeText
            && UtteranceClassifier.IsRephraseRequest(freeText.Value);
        string? lastQuestionId = rephrasedPrompt
            ? reply.State.Protocol is null ? reply.State.LastQuestionId : null
            : reply.State.LastQuestionId == state.LastQuestionId && !repeatedQuestion && !retryingAfterUnclearInput
                ? null
                : reply.State.LastQuestionId;
        string? fragment = input is CompanionInput.FreeText { Value: { Length: > 0 and <= 512 } } message
            ? message.Value.Trim()
            : null;
        CompanionState updated = (reply.State with { LastQuestionId = lastQuestionId })
            .SaveEpisodeProgress(!ReferenceEquals(reply.State.RecentTexts, state.RecentTexts));
        if (updated is { ActiveEpisodeTurn: { } episode, NewPlan: { } plan, NewEventCheckIn: false } && plan != state.NewPlan)
        {
            updated = updated with
            {
                OpenPlan = plan,
                OpenPlanAt = now.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                PlanEpisodeTurn = episode,
                PlanResolved = false
            };
        }

        return reply with
        {
            State = updated with
            {
                RecentReplies = Remember(state.RecentReplies, reply.Messages),
                PendingEpisodeTurns = lastQuestionId is EpisodeQuestionId or EpisodeDetailsQuestionId ? updated.PendingEpisodeTurns : [],
                PreviousCrisisFragment = fragment,
                PreviousCrisisFragmentAtUtc = fragment is null ? null : now
            }
        };
    }

    private CompanionReply Compute(CompanionState state, bool namePending, CompanionInput input) => WithPending(input switch
    {
        CompanionInput.FreeText text => RespondToText(state, text.Value, namePending),
        CompanionInput.ThoughtRecord record => RespondToThoughtRecord(state, record),
        CompanionInput.QuickReply quick => RespondToQuickReply(state, quick.Reply),
        _ => CompanionReply.Empty(state)
    });

    private CompanionReply RespondToThoughtRecord(CompanionState state, CompanionInput.ThoughtRecord record)
    {
        SituationAnalysis analysis = analyzer.Analyze(record.Situation);
        CompanionState updated = RememberMeaningfulContext(state, state, record.Format(english), analysis, analysis.Emotion)
            with { Turns = state.Turns + 1, SavedThoughtRecord = record, CheckedConclusion = null };
        string question = !string.IsNullOrWhiteSpace(record.LaterConclusion)
            ? english ? "Looking at your first conclusion and what you wrote later, what feels clearer now?"
                      : "Если сравнить первый вывод и то, что вы записали позже, что сейчас стало яснее?"
            : !string.IsNullOrWhiteSpace(record.LaterEvent)
                ? english ? "Does what happened next change how you see the situation?"
                          : "То, что произошло после, изменило ваш взгляд на ситуацию?"
                : english ? "What would you like to look at more closely in this situation or in your conclusion?"
                          : "Что вам хочется подробнее обсудить в этой ситуации или в своём выводе?";
        return Reply([question], [], updated, analysis.Emotion, ParseTheme(updated.Theme));
    }

    private static string Prefix(string message) => message.Length <= RememberedPrefixLength ? message : message[..RememberedPrefixLength];

    private static bool RepeatsRecent(CompanionReply reply, CompanionState state) =>
        reply.Messages.Any(candidate =>
            state.RecentReplies.Any(recent => IsNearDuplicate(candidate, recent)));

    private static bool IsNearDuplicate(string candidate, string recent)
    {
        string left = Prefix(candidate);
        string right = Prefix(recent);
        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return true;
        }

        if (HasNegation(left) != HasNegation(right))
        {
            return false;
        }

        if (left.TrimEnd().EndsWith('?') != right.TrimEnd().EndsWith('?'))
        {
            return false;
        }

        string[] candidateWords = MeaningfulReplyWords(left);
        string[] recentWords = MeaningfulReplyWords(right);
        if (candidateWords.SequenceEqual(recentWords, StringComparer.Ordinal))
        {
            return true;
        }

        if (candidateWords.Length < 3 || recentWords.Length < 3)
        {
            return false;
        }

        int sharedWords = OrderedSharedWords(candidateWords, recentWords);
        int shorterLength = Math.Min(candidateWords.Length, recentWords.Length);
        int longerLength = Math.Max(candidateWords.Length, recentWords.Length);

        return sharedWords >= 3
            && sharedWords / (double)shorterLength >= 0.8
            && sharedWords / (double)longerLength >= 0.65;
    }

    private static bool HasNegation(string text)
    {
        string normalized = new(text.ToLowerInvariant()
            .Replace('’', (char)39)
            .Select(character => char.IsLetterOrDigit(character) || character == (char)39 ? character : ' ')
            .ToArray());

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(word => ReplyNegations.Contains(word));
    }

    private static int OrderedSharedWords(string[] first, string[] second)
    {
        int[] previous = new int[second.Length + 1];
        int[] current = new int[second.Length + 1];

        foreach (string word in first)
        {
            for (int index = 0; index < second.Length; index++)
            {
                current[index + 1] = string.Equals(word, second[index], StringComparison.Ordinal)
                    ? previous[index] + 1
                    : Math.Max(previous[index + 1], current[index]);
            }

            (previous, current) = (current, previous);
            Array.Clear(current, 0, current.Length);
        }

        return previous[^1];
    }


    private static string[] MeaningfulReplyWords(string text)
    {
        string normalized = new(text.ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : ' ')
            .ToArray());

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !ReplyStopWords.Contains(word))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<string> Remember(IReadOnlyList<string> recent, IReadOnlyList<string> messages) =>
        [.. recent.Concat(messages.Select(Prefix)).TakeLast(RememberedReplies)];

    private int Hour() => _time.GetLocalNow().Hour;

    /// <summary>Message posted when the person comes back from a practice started in this chat.</summary>
    public CompanionReply FollowUpAfterPractice(CompanionState state) => WithPending(new(
        [CompanionDialogueContent.FollowUpAfterPractice(english)],
        RatingReplies(),
        null,
        state with
        {
            LastPractice = state.PendingPractice,
            LastLaunchedPractice = state.PendingPractice,
            PendingPractice = null,
            PendingPracticeStartedUtc = null,
            PendingPracticeLaunchId = null,
            AwaitingPostPracticeRating = true,
            ScaleAsked = true
        },
        ParseEmotion(state.Emotion),
        null));

    /// <summary>A bare "yes" or "no" is an answer only if the last thing the companion did was ask something.</summary>
    private static CompanionReply WithPending(CompanionReply reply)
    {
        if (reply.Messages.Count == 0)
        {
            return reply;
        }

        string last = reply.Messages[^1].TrimEnd();
        bool asked = last.EndsWith('?');
        return reply with { State = reply.State with { QuestionPending = asked, LastQuestion = asked ? last : reply.State.LastQuestion } };
    }

    /// <summary>
    /// A message the engine could not understand (digits, key mashing, one or two empty words) raises <see cref="CompanionState.UnclearStreak"/>;
    /// anything it did understand resets it, so the "pick a feeling" help only appears after several misses in a row.
    /// </summary>
    private CompanionReply RespondToText(CompanionState previous, string raw, bool namePending)
    {
        CompanionReply reply = RespondToTextCore(previous, raw, namePending);
        return reply.State.UnclearStreak > previous.UnclearStreak|| reply.State.UnclearStreak == 0
            ? reply
            : reply with { State = reply.State with { UnclearStreak = 0 } };
    }

    private CompanionReply RespondToTextCore(CompanionState previous, string raw, bool namePending, bool allowTopicSwitch = true)
    {
        string text = raw.Trim();
        if (text.Length == 0)
        {
            return CompanionReply.Empty(previous);
        }

        text = FixWrongLayout(text);

        if (RespondToListeningRequest(previous, text) is { } listening)
        {
            return listening;
        }

        if (previous.Protocol is null)
        {
            string request = UtteranceText.Normalize(text);
            if (HandleGuide(previous, request, text) is { } guided)
            {
                return guided;
            }
            if (previous is { QuestionPending: true, LastQuestionId: "pattern" }
                && request is "да" or "нет" or "это разные ситуации" or "yes" or "no" or "different situations")
            {
                return RespondToActChip(previous with { Turns = previous.Turns + 1 },
                    request is "да" or "yes" ? "pattern:yes" : "pattern:no",
                    ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            if (RequestsPlan(request))
            {
                var recalled = previous with { Turns = previous.Turns + 1 };
                return previous.OpenPlan is { } recalledPlan
                    ? RecallPlan(recalled, recalledPlan)
                    : Reply([english ? "I don’t have an open step to show." : "Сейчас нет незавершённого шага."],
                        [], recalled with { LastQuestionId = null }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            if (RequestsExperiment(request))
            {
                if (previous is { OpenPlan: { } pendingStep, EventCheckIn: false, Prediction: not null, PredictionRating: >= 0 and <= 10 })
                {
                    return RecallPlan(previous with { Turns = previous.Turns + 1 }, pendingStep);
                }
                return StartProtocol(previous, CompanionProtocolContent.Experiment, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            if (request is "напомни мой эксперимент" or "напомни результат эксперимента" or "recall my experiment" or "show my experiment")
            {
                string result = previous.RememberedExperiment ?? (english ? "No experiment saved for other chats yet."
                    : "Для других чатов пока нет сохранённого эксперимента.");
                return Reply([result], [], previous with { Turns = previous.Turns + 1, LastQuestionId = null },
                    ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            if (request is "забудь мой эксперимент" or "забудь эксперимент" or "forget my experiment")
            {
                return Reply([english ? "I won't recall it in other chats." : "Больше не буду вспоминать его в других чатах."],
                    [], previous with { RememberedExperiment = null, Turns = previous.Turns + 1 }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
        }

        if (previous.Protocol is null
            && (previous.CheckedConclusion ?? previous.SavedThoughtRecord?.LaterConclusion ?? previous.SavedThoughtRecord?.Conclusion) is { Length: > 0 } conclusion
            && UtteranceText.Normalize(text) is "какой был мой вывод" or "к чему я пришел" or "к чему я пришла"
                or "напомни мой вывод" or "what was my conclusion" or "what did i conclude" or "remind me of my conclusion")
        {
            string answer = english ? $"You wrote “{conclusion}”." : $"Вы записали «{conclusion}».";
            return Reply([answer], [], previous with { Turns = previous.Turns + 1, AwaitingPostPracticeRating = false,
                PracticeBaseline = null, LastPractice = null, LastIntensityAtUtc = null },
                ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if (previous.SavedThoughtRecord is { } saved && ReadSavedThoughtRecord(text, saved) is { } savedAnswer)
        {
            return Reply([savedAnswer], [], previous with { Turns = previous.Turns + 1 },
                ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if (allowTopicSwitch && TryReadTopicSwitch(text, out string nextTopic))
        {
            CompanionState next = StartNewTopic(previous);
            if (nextTopic.Length > 0)
            {
                return RespondToTextCore(next, nextTopic, namePending: false, allowTopicSwitch: false);
            }

            return AskForNewTopic(next);
        }

        // An explicit interrupt or question about the current prompt must not be recorded as an exercise answer.
        if (previous.Protocol is not null)
        {
            if (previous is { Protocol: CompanionProtocolContent.Think, ProtocolStep: 0 }
                && UtteranceText.Normalize(text) is "не знаю как сформулировать" or "не могу сформулировать" or "не знаю что написать"
                    or "i dont know how to put it" or "i dont know what to write")
            {
                return Reply([english ? "Try finishing “When that happened, I thought …”. What words come up?"
                    : "Попробуйте продолжить фразу «Когда это произошло, я подумал…». Какие слова приходят в голову?"],
                    [CompanionProtocolContent.StopChip(english)], previous with { Turns = previous.Turns + 1 },
                    ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            if (previous is { Protocol: CompanionProtocolContent.Think, ProtocolStep: >= 2 and <= 4 }
                && AfterPrefix(text, "мой вывод: ", "мой вывод — ", "my conclusion: ") is { Length: <= MaxProtocolNote } conclusionText)
            {
                var notes = previous.ProtocolNotes.Take(4).ToList();
                while (notes.Count < 4)
                {
                    notes.Add(string.Empty);
                }
                notes.Add(conclusionText);
                return AskProtocol(previous with { ProtocolNotes = notes, ProtocolStep = CompanionProtocolContent.ThinkBeliefAfter,
                    Turns = previous.Turns + 1 }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }
            previous = previous with { LastQuestionId = null, LastIntensityAtUtc = null };

            // Belief ratings can be typed just like they can be tapped; keep numeric answers out of the "unclear" path.
            if (TryParseRating(text, out int protocolRating)
                && (IsProtocolScale(previous)
                    || IsTraumaRatingStep(previous)))
            {
                return ContinueProtocol(previous, null, protocolRating);
            }

            // A short prediction or outcome can look like a bare refusal to the general classifier.
            if (previous is { Protocol: CompanionProtocolContent.Experiment or CompanionProtocolContent.Review, ProtocolStep: 0 }
                && UtteranceText.Normalize(text) is "no answer" or "no reply" or "нет ответа" or "не ответили" or "ответа нет")
            {
                return ContinueProtocol(previous, text, null);
            }
            if (UtteranceClassifier.IsUnderstandingCorrection(text)
                || UtteranceClassifier.ReadWordingRequest(text) is not null
                || CompanionDecisionContent.ReadChoice(text) is not null
                || CompanionUserDecision.ReadChoice(text) is not null)
            {
                return RespondToTextCore(EndProtocol(previous), text, namePending: false);
            }

            CompanionEmotion protocolEmotion = ParseEmotion(previous.Emotion);
            CompanionTheme? protocolTheme = ParseTheme(previous.Theme);
            if (ReadProtocolQuestion(text) is { } skip)
            {
                return ExplainProtocolQuestion(previous, protocolEmotion, protocolTheme, skip);
            }

            if (IsProtocolStopRequest(text))
            {
                return StopProtocol(previous, protocolEmotion, protocolTheme);
            }

            Utterance protocolRequest = UtteranceClassifier.Classify(text, hasFeeling: false);
            // A success can be the counterexample the person was just asked for.
            if ((previous is { Protocol: CompanionProtocolContent.Think, ProtocolStep: 3 }
                or { Protocol: CompanionProtocolContent.Review, ProtocolStep: 0 })
                && protocolRequest is Utterance.SharesAchievement or Utterance.SharesGoodNews)
            {
                return ContinueProtocol(previous, text, null);
            }
            if (protocolRequest is Utterance.AsksToRepeat or Utterance.AsksToRephrase)
            {
                return RespondToQuestionRequest(
                    previous,
                    previous,
                    english,
                    protocolEmotion,
                    protocolTheme,
                    rephrase: protocolRequest == Utterance.AsksToRephrase);
            }

            if (protocolRequest is Utterance.Goodbye or Utterance.RefusesToTalk or Utterance.DeclinesPractice)
            {
                return StopProtocol(previous, protocolEmotion, protocolTheme);
            }

            if (protocolRequest == Utterance.SkipsQuestion)
            {
                return ExplainProtocolQuestion(previous, protocolEmotion, protocolTheme, skip: true);
            }

            if (protocolRequest is Utterance.DontKnow or Utterance.Acknowledge or Utterance.Yes or Utterance.No or Utterance.Noise or Utterance.Reaction or Utterance.Exclaims)
            {
                CompanionReply prompt = AskProtocol(previous, protocolEmotion, protocolTheme);
                return prompt with { Messages = [CompanionSmallTalk.ProtocolNeedAnswer(english), .. prompt.Messages] };
            }

            if (protocolRequest != Utterance.Statement)
            {
                return RespondToTextCore(EndProtocol(previous), text, namePending: false);
            }

            return ContinueProtocol(previous, text, null);
        }

        // "Okay, let us try" right after an offer starts that practice, instead of listing the offer again.
        if (previous.OfferedPrimary is { } offered && previous.TurnsSinceOffer == 0
            && Enum.TryParse(offered, out TechniqueId offeredId) && Enum.IsDefined(offeredId) && UtteranceClassifier.AcceptsOffer(text))
        {
            return RespondToQuickReply(previous, new ChatQuickReply(ChatQuickReplyKinds.Practice, string.Empty, offered));
        }

        previous = previous with { LastIntensityAtUtc = null };
        SituationAnalysis single = analyzer.Analyze(text);
        string normalized = UtteranceText.Normalize(text);
        if (TryReadThemeCorrection(previous, text, out string replacement))
        {
            return RespondToStatement(StartNewTopic(previous), replacement, analyzer.Analyze(replacement));
        }

        if (ExplicitlyFeelsCalmNow(text))
        {
            CompanionState calmer = previous.WithText(text) with
            {
                Emotion = nameof(CompanionEmotion.Unknown),
                Secondary = nameof(CompanionEmotion.Unknown),
                EmotionExplicitlyCleared = true,
                AwaitingPostPracticeRating = false,
                LastQuestionId = null,
                OfferedPrimary = null,
                OfferedAlternative = null
            };
            string acknowledged = english ? "I hear that you feel calmer now." : "Понимаю, сейчас вам спокойнее.";
            return Reply([acknowledged], [], calmer, CompanionEmotion.Unknown, ParseTheme(calmer.Theme));
        }
        if (single.AllowsBodyFocus)
        {
            previous = previous with { AvoidsBodyFocus = false };
        }
        else if (single.AvoidsBodyFocus)
        {
            previous = previous with { AvoidsBodyFocus = true };
        }

        single = single with { AvoidsBodyFocus = previous.AvoidsBodyFocus };

        if (previous.QuestionPending && IsScaleQuestion(previous) && normalized is "а почему" or "почему" or "why" or "but why")
        {
            string clarify = english ? "Are you asking why I suggested the rating, or why you feel this way?"
                : "Вы спрашиваете, зачем я предложил оценку, или почему вам сейчас так?";
            return Reply([clarify], [], previous with { LastQuestionId = "scale_clarification" },
                ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if (previous.LastQuestionId == "scale_clarification"
            && normalized is "зачем нужна оценка" or "зачем оценивать" or "про оценку" or "зачем вы предложили оценку"
                or "why the rating" or "why rate it" or "what is the rating for" or "why did you suggest the rating"
                or "why do i need to rate it" or "the rating")
        {
            string reason = english
                ? "A rating gives us a reference point if you want to notice a change. You can skip it."
                : "Оценка помогает заметить, как меняется напряжение. Этот вопрос можно пропустить.";
            return Reply([reason, CompanionDialogueContent.ScaleQuestion(english)], RatingReplies(),
                previous with { LastQuestionId = null }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if ((previous.AwaitingPostPracticeRating || previous.LastQuestionId == PracticeFeedbackQuestionId)
            && ReadPracticeFeedback(normalized, out bool closing) is { } feedback)
        {
            string response = CompanionDialogueContent.PracticeFeedback(feedback, english, closing);
            string? practice = previous.LastPractice ?? previous.LastLaunchedPractice;
            return Reply([response], [], previous with
            {
                Turns = previous.Turns + 1,
                AwaitingPostPracticeRating = false,
                PracticeBaseline = null,
                LastPractice = null,
                LastQuestionId = null,
                OfferedPrimary = null,
                OfferedAlternative = null,
                HelpedPractices = feedback > 0 && practice is not null
                    ? [.. previous.HelpedPractices, practice] : previous.HelpedPractices,
                LastUnhelpfulPractice = UpdatedPracticeFeedback(previous, feedback),
                ImmediateEffect = feedback
            }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if (previous is { EventCheckIn: true, OpenPlan: not null, QuestionPending: true, LastQuestionId: PlanQuestionId })
        {
            if (normalized is "пока нет" or "еще нет" or "пока не прошло" or "not yet" or "later" or "позже")
            {
                return ListeningReply(previous, english ? "We can come back to it later." : "Вернёмся к этому позже.");
            }
            if (normalized is "закрыть тему" or "не хочу обсуждать" or "не спрашивай больше" or "drop this topic" or "dont ask again")
            {
                return DropEvent(previous with { Turns = previous.Turns + 1 });
            }
            if (UtteranceClassifier.Classify(text, single.Emotion != CompanionEmotion.Unknown) is Utterance.Statement
                or Utterance.SharesAchievement or Utterance.SharesGoodNews)
            {
                previous = CloseStalePlanQuestion(previous) with { PlanResolved = true };
            }
        }
        bool answeringPlanQuestion = !previous.EventCheckIn && previous is { QuestionPending: true, LastQuestionId: PlanQuestionId };
        bool explicitCompletion = !previous.EventCheckIn && previous.OpenPlan is { } openPlan && IsExplicitPlanCompletion(text, openPlan);
        if (previous.OpenPlan is not null
            && (previous.PlanEpisodeTurn is null || previous.PlanEpisodeTurn == previous.ActiveEpisodeTurn)
            && (explicitCompletion ? "done" : answeringPlanQuestion ? CompanionCaseContent.ReadPlanOutcome(text) : null) is { } planOutcome)
        {
            if (planOutcome == "pending")
            {
                string message = english ? "The step is still open. Would you like to talk about what got in the way?"
                    : "Шаг пока остаётся в плане. Хотите поговорить о том, что помешало?";
                return Reply([message], [], previous with { Turns = previous.Turns + 1, LastQuestionId = null },
                    ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }

            CompanionState answeredPlan = previous with { OpenPlan = null, OpenPlanAt = null, PlanEpisodeTurn = null, PlanResolved = true };
            if (explicitCompletion || previous.Prediction is not null
                || (WordCount(text) <= 3 && single.Emotion == CompanionEmotion.Unknown && !HasSpecificSituationContext(single)))
            {
                return AnswerPlan(previous with { Turns = previous.Turns + 1 }, planOutcome,
                    ParseEmotion(answeredPlan.Emotion), ParseTheme(answeredPlan.Theme));
            }

            return RespondToStatement(answeredPlan, text, single);
        }

        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        if (RespondToEpisodeReference(previous, text, single, today) is { } episodeReply)
        {
            return episodeReply;
        }

        if (TryCorrectPerson(previous, text, out CompanionState corrected))
        {
            return Reply([CompanionActContent.PersonCorrected(english)], [], corrected.WithText(text),
                ParseEmotion(corrected.Emotion), ParseTheme(corrected.Theme));
        }

        int sentenceEnd = text.IndexOfAny(['.', '!', '?', '\n']);
        if (sentenceEnd > 0 && TryCorrectPerson(previous, text[..sentenceEnd], out corrected))
        {
            previous = corrected;
            single = single with { Persons = analyzer.Analyze(text[(sentenceEnd + 1)..]).Persons };
        }

        if (previous.Person is { } activePerson
            && single.Persons is [var namedPerson] && namedPerson.ToString() != activePerson
            && !single.EmotionAttributedToOther
            && (single.Emotion != CompanionEmotion.Unknown || single.Event != CompanionEvent.None))
        {
            previous = StartNewTopic(previous);
        }

        previous = BindDatedEpisode(previous, text, single, today);

        if (UtteranceClassifier.ExplicitlyDeclinesPractices(text))
        {
            previous = previous with { PracticesDeclined = true };
        }

        if (RespondToReflection(previous, text, normalized, single) is { } reflection)
        {
            return reflection;
        }
        if (RespondToDecisionOrContextualWhy(previous, text, single) is { } decisionReply)
        {
            return decisionReply;
        }

        if (!single.HasLoss && !single.MentionsTrauma && !single.IsFlashback && !single.HasBodySymptoms
            && !single.EmotionAttributedToOther && !previous.GriefShared
            && single.Emotion != CompanionEmotion.Panic && ParseEmotion(previous.Emotion) != CompanionEmotion.Panic
            && CompanionCaseContent.ParseGoal(text, asked: false) != CompanionCaseContent.GoalVent
            && UtteranceClassifier.ReadWordingRequest(text) is { } wordingRequest)
        {
            CompanionState updated = UpdateCurrentContext(previous, single);
            CompanionEmotion emotion = ParseEmotion(updated.Emotion);
            updated = RememberMeaningfulContext(updated, previous, text, single, emotion) with
            {
                Turns = previous.Turns + 1,
                OfferedPrimary = null,
                OfferedAlternative = null,
                LastQuestionId = null,
                LastQuestion = null,
                AwaitingPostPracticeRating = false
            };
            return Reply([CompanionActContent.SuggestedWording(wordingRequest, english)], [], updated, emotion, ParseTheme(updated.Theme));
        }

        Utterance act = UtteranceClassifier.Classify(text, single.Emotion != CompanionEmotion.Unknown);
        if (previous.Decision is { } currentDecision && previous.Turns - currentDecision.Turn > 4)
        {
            previous = previous with { Decision = null };
        }

        if (HasRememberedSituation(previous) && !HasCurrentSituationContext(single) && single.Emotion == CompanionEmotion.Unknown
            && (normalized.StartsWith("а еще ", StringComparison.Ordinal) || normalized.StartsWith("and also ", StringComparison.Ordinal)
                || normalized.StartsWith("also ", StringComparison.Ordinal)))
        {
            return AskWhichSituation(previous with { PendingSituation = text[..Math.Min(text.Length, 500)], Turns = previous.Turns + 1 });
        }

        if (previous.PendingSituation is { } pending)
        {
            bool namesNew = NamesPendingSituation(normalized, pending);
            bool namesEarlier = previous.RecentTexts.Any(disclosure => NamesPendingSituation(normalized, disclosure));
            if (normalized is "предыдущую" or "про предыдущую" or "the earlier one" || (namesEarlier && !namesNew))
            {
                return Reply([english ? "What would be most useful to figure out about the earlier situation?"
                    : "Что в предыдущей ситуации вам сейчас важнее всего прояснить?"], [],
                    previous with { PendingSituation = null, LastQuestionId = null }, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
            }

            if (normalized is "новую" or "последнюю" or "the new one" or "the last one"
                || (namesNew && !namesEarlier))
            {
                return RespondToTextCore(StartNewTopic(previous), pending, namePending: false, allowTopicSwitch: false);
            }

            if (act == Utterance.AsksForAdvice && !HasUserContext(single)
                || normalized.StartsWith("про ", StringComparison.Ordinal) || normalized.StartsWith("about ", StringComparison.Ordinal))
            {
                return AskWhichSituation(previous);
            }
        }
        if (act == Utterance.DeclinesPractice && UtteranceClassifier.IsExplicitAdviceRequest(text))
        {
            act = Utterance.AsksForAdvice;
        }
        // A support preference can be part of a story: retain both instead of discarding the disclosure.
        if (CompanionCaseContent.ParseGoal(text, asked: previous.LastQuestionId == CompanionCaseContent.GoalQuestionId) is { } typedGoal
            && (WordCount(text) <= 12 || typedGoal == CompanionCaseContent.GoalVent)
            && !UtteranceClassifier.IsUnderstandingCorrection(text))
        {
            if (typedGoal == CompanionCaseContent.GoalVent && (HasUserContext(single) || WordCount(text) > 12))
            {
                CompanionState withGoal = previous with { Goal = typedGoal, GoalAsked = true };
                return RespondToStatement(withGoal, text, single);
            }

            if (typedGoal == CompanionCaseContent.GoalUnderstand
                && act == Utterance.AsksForAdvice && UtteranceClassifier.IsExplicitAdviceRequest(text))
            {
                previous = previous with { Goal = typedGoal, GoalAsked = true };
            }
            else
            {
                return RespondToGoal(UpdateCurrentContext(previous, single) with { Turns = previous.Turns + 1 }, typedGoal);
            }
        }

        bool deniesCurrentEvent = DeniesCurrentEvent(previous, single);

        if ((previous.QuestionPending || previous.UnclearStreak == 1)
            && CompanionCaseContent.FollowUpWhenUnsure(previous.LastQuestionId, normalized, english) is { } easierQuestion)
        {
            return Reply([easierQuestion], [], previous with { LastQuestionId = null, Turns = previous.Turns + 1 },
                ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        // After one unreadable message, the original question can still receive a specific answer.
        // Timing cues like "again" must not override a new disclosure or a direct request.
        if ((previous.QuestionPending || previous.UnclearStreak == 1)
            && act is Utterance.Statement or Utterance.Yes or Utterance.No or Utterance.Acknowledge
            && single.Emotion == CompanionEmotion.Unknown
            && single.NegatedEmotions.Count == 0
            && !single.HasBodySymptoms
            && !deniesCurrentEvent
            && (single.Event == CompanionEvent.None || single.Event == CompanionCaseContent.ParseEvent(previous.Event))
            && WordCount(text) <= 8 && CompanionCaseContent.ReadChoice(previous.LastQuestionId, text) is { } choice
            && CompanionCaseContent.FollowUp(previous.LastQuestionId, choice, english, force: true) is { } followUp)
        {
            CompanionState answered = UpdateCurrentContext(previous, single).WithText(text) with { TurnsSinceOffer = Math.Min(previous.TurnsSinceOffer + 1, 99) };
            return Reply([followUp], [], answered with { LastQuestionId = null }, ParseEmotion(answered.Emotion), ParseTheme(answered.Theme));
        }

        if (previous.LastQuestionId == "recap" && IsTypedRecapCorrection(text))
        {
            act = Utterance.No;
        }

        if (act == Utterance.AsksForAdvice && previous.Goal == CompanionCaseContent.GoalVent
            && !UtteranceClassifier.IsExplicitAdviceRequest(text))
        {
            act = Utterance.Statement;
        }

        if (act is Utterance.Yes or Utterance.No && !previous.QuestionPending)
        {
            act = Utterance.Acknowledge;
        }

        // "7" typed as text answers the tension question exactly like the chip does.
        if (TryParseRating(text, out int typedRating) && (previous.AwaitingPostPracticeRating || IsScaleQuestion(previous)))
        {
            return RespondToRating(previous, typedRating, ParseEmotion(previous.Emotion), ParseTheme(previous.Theme));
        }

        if (act == Utterance.Noise)
        {
            bool digits = UtteranceClassifier.IsDigitsOnly(text);
            if (digits && previous.QuestionPending && !IsScaleQuestion(previous) && IsShortNumber(text))
            {
                // "5" after "how many times a week?" answers a question; "1111" answers nothing, and bare digits with nothing asked are noise.
                act = Utterance.Statement;
            }
            else
            {
                return RespondToNoise(previous, text, digits);
            }
        }

        // "хорошо" after a question about the problem is agreement; only in a chat with no problem yet it is good news.
        if (act == Utterance.SharesGoodNews && previous.QuestionPending && ParseEmotion(previous.Emotion) != CompanionEmotion.Unknown && text.Split(' ').Length <= 3)
        {
            act = Utterance.Yes;
        }

        // Right after "what should I call you?" a short reply is a name, unless it is a feeling or another kind of move.
        if (namePending && act == Utterance.Statement && single.Emotion == CompanionEmotion.Unknown && UtteranceClassifier.LooksLikeBareName(text, out string bareName))
        {
            return Introduce(previous, bareName);
        }

        if (act == Utterance.IntroducesSelf && UtteranceClassifier.TryExtractName(text, out string given))
        {
            return Introduce(previous, given);
        }

        bool deniesCurrentEmotion = single.NegatedEmotions.Contains(ParseEmotion(previous.Emotion));
        if (act == Utterance.Statement && !previous.QuestionPending && IsUnclearShort(text, single)
            && !(previous.ContextNotes.Count > 0 && IsReturningReference(text))
            && !deniesCurrentEmotion && !deniesCurrentEvent)
        {
            return RespondToUnclear(previous);
        }

        return act == Utterance.Statement
            ? RespondToStatement(previous, text, single)
            : RespondToConversationalMove(previous, act, text, single);
    }

    /// <summary>Russian typed on the English layout ("ghbdtn" for "привет"): used only when the Russian reading means something to the engine,
    /// so an English "hello" typed in a Russian chat stays "hello".</summary>
    private string FixWrongLayout(string text)
    {
        if (english || UtteranceClassifier.TryFixLayout(text) is not { } mapped)
        {
            return text;
        }

        bool meaningful = analyzer.Analyze(mapped).Emotion != CompanionEmotion.Unknown
            || UtteranceClassifier.Classify(mapped, hasFeeling: false) is not (Utterance.Statement or Utterance.Noise);
        return meaningful ? mapped : text;
    }

    /// <summary>One or two words that name no feeling, topic, person or symptom, said when nothing was asked.</summary>
    private static bool IsUnclearShort(string text, SituationAnalysis analysis) =>
        text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries).Length <= 2
        && analysis.Emotion == CompanionEmotion.Unknown
        && analysis.Themes.Count == 0
        && analysis.Persons is not { Count: > 0 }
        && !analysis.HasBodySymptoms
        && !analysis.IsIntense;

    /// <summary>A number a person could plausibly give as an answer: one to three digits ("5", "30", "120"), not "1111".</summary>
    private static bool IsShortNumber(string text)
    {
        string trimmed = text.Trim().TrimEnd('.', '!');
        return trimmed.Length is >= 1 and <= 3 && trimmed.All(char.IsDigit);
    }

    private static CompanionState StartNewTopic(CompanionState previous) => EndProtocol(previous) with
    {
        Emotion = nameof(CompanionEmotion.Unknown),
        EmotionExplicitlyCleared = false,
        Secondary = nameof(CompanionEmotion.Unknown),
        Theme = null,
        Person = null,
        Event = null,
        RecentTexts = [],
        PendingSituation = null,
        SavedThoughtRecord = null,
        CheckedConclusion = null,
        ActiveEpisodeTurn = null,
        Decision = null,
        StandaloneUserDecision = null,
        PendingEpisodeTurns = [],
        FirstQuote = null,
        AskedQuestions = [],
        LastQuestion = null,
        LastQuestionId = null,
        QuestionPending = false,
        AwaitingPostPracticeRating = false,
        LastPractice = null,
        LastLaunchedPractice = null,
        LastUnhelpfulPractice = null,
        PracticeBaseline = null,
        LastIntensityAtUtc = null,
        HasSwitchedTopic = true,
        TopicFirstIntensity = null,
        ScaleAsked = false,
        GriefShared = false,
        TraumaAcknowledged = false,
        Goal = null,
        GoalAsked = false,
        OfferedPrimary = null,
        OfferedAlternative = null,
        TurnsSinceOffer = 0,
        LastRecapTurn = previous.Turns,
        UnknownStreak = 0
    };

    private CompanionReply AskForNewTopic(CompanionState next) =>
        Reply([CompanionActContent.OtherTopic(english)], [], next with { Turns = next.Turns + 1 }, CompanionEmotion.Unknown, null);

    private CompanionReply AskWhichSituation(CompanionState state) =>
        Reply([english ? "Do you want to discuss what you just mentioned, or the earlier situation?"
            : "Хотите обсудить то, что только что упомянули, или предыдущую ситуацию?"], [],
            state with { LastQuestionId = "choose_situation" }, ParseEmotion(state.Emotion), ParseTheme(state.Theme));

    private static bool NamesPendingSituation(string selection, string pending)
    {
        int prefix = selection.StartsWith("про ", StringComparison.Ordinal) ? 4
            : selection.StartsWith("about ", StringComparison.Ordinal) ? 6 : 0;
        if (prefix == 0)
        {
            return false;
        }

        string reference = selection[prefix..];
        string[] words = UtteranceText.Normalize(pending).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Contains(reference, StringComparer.Ordinal)
            || (reference.Length >= 4 && words.Contains(reference[..^1], StringComparer.Ordinal));
    }

    private string? ReadSavedThoughtRecord(string text, CompanionInput.ThoughtRecord record) =>
        UtteranceText.Normalize(text) switch
        {
            "what did i originally conclude" or "what was my original conclusion"
                or "какой у меня был первый вывод" or "что я решил изначально" or "что я решила изначально"
                or "какой был исходный вывод" or "какой был первый вывод" =>
                english ? $"Your original conclusion was: “{record.Conclusion}”." : $"Первый вывод был таким: «{record.Conclusion}».",
            "what happened afterwards" or "what happened next" or "what happened after that"
                or "что произошло после" or "что было потом" or "что случилось потом" =>
                string.IsNullOrWhiteSpace(record.LaterEvent)
                    ? english ? "The record has no note about what happened next." : "В разборе нет записи о том, что произошло после."
                    : english ? $"You wrote that this happened next: “{record.LaterEvent}”." : $"О том, что произошло после, вы записали: «{record.LaterEvent}».",
            "what did my conclusion change to" or "how did my conclusion change" or "what was my updated conclusion"
                or "как изменился вывод" or "как изменился мой вывод" or "каким стал вывод" or "какой был новый вывод" =>
                string.IsNullOrWhiteSpace(record.LaterConclusion)
                    ? english ? "The record has no updated conclusion." : "В разборе нет обновлённого вывода."
                    : english ? $"Your updated conclusion was: “{record.LaterConclusion}”." : $"Позже вы записали такой вывод: «{record.LaterConclusion}».",
            _ => null
        };

    private bool TryReadThemeCorrection(CompanionState state, string text, out string replacement)
    {
        replacement = string.Empty;
        if (ParseTheme(state.Theme) is not { } current)
        {
            return false;
        }

        var correction = ThemeCorrection().Match(UtteranceText.WithoutQuotedSpeech(text));
        if (!correction.Success || !analyzer.Analyze(correction.Groups["rejected"].Value).Themes.Contains(current))
        {
            return false;
        }

        replacement = correction.Groups["replacement"].Value.Trim();
        return replacement.Length > 0;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:(?:no|нет)\s*,\s*)?(?:(?:this is about|речь о|это про)\s+(?<replacement>[^.!?\r\n]+?)[,;]\s*(?:not|не про|не о)\s+(?<rejected>[^.!?,;\r\n]+)|(?:not about|не про|не о)\s+(?<rejected>[^.!?,;\r\n]+)[,;]\s*(?:but(?: about)?|а(?: про| о)?)\s+(?<replacement>[^.!?\r\n]+))[.!?]?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex ThemeCorrection();

    private static bool ExplicitlyFeelsCalmNow(string text) => CalmNow().IsMatch(UtteranceText.WithoutQuotedSpeech(text));

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:(?:нет|no)\s*,\s*)?(?:мне (?:уже|сейчас|теперь) спокойно|(?:сейчас|теперь) мне спокойно|я (?:уже|сейчас|теперь) (?:спокоен|спокойна)|(?:i feel (?:fine|calm|better)|i(?:['’]m| am) (?:fine|calm|better)) now)(?:[.!]|[.!]\s+(?:i was [^.!?\r\n]+\b(?:yesterday|earlier)\b[^.!?\r\n]*|(?:вчера|раньше) [^.!?\r\n]+)[.!]?)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex CalmNow();

    private static bool TryReadTopicSwitch(string text, out string topic)
    {
        foreach (string phrase in TopicSwitchPhrases)
        {
            if (text.StartsWith(phrase, StringComparison.OrdinalIgnoreCase)
                && (text.Length == phrase.Length || !char.IsLetterOrDigit(text[phrase.Length])))
            {
                topic = text[phrase.Length..].TrimStart(' ', ',', ':', '.', '!', '?', '—', '–', '-', '\n', '\r');
                return true;
            }
        }

        topic = string.Empty;
        return false;
    }

    private static int? ReadPracticeFeedback(string normalized, out bool closing)
    {
        closing = false;
        foreach (string suffix in new[] { " спасибо", " thanks", " thank you" })
        {
            if (normalized.EndsWith(suffix, StringComparison.Ordinal))
            {
                normalized = normalized[..^suffix.Length];
                closing = true;
                break;
            }
        }

        // Match the whole answer. A longer message may qualify or contradict the first clause.
        return normalized switch
        {
            "легче" or "стало легче" or "мне легче" or "лучше" or "немного легче" or "мне стало легче"
                or "мне стало лучше" or "мне лучше" or "стало лучше" or "стало немного лучше" or "стало немного легче"
                or "помогло" or "мне помогло" or "практика помогла" or "better" or "a bit better" or "easier"
                or "i feel better" or "i feel a bit better" or "a little better" or "it helped" or "that helped" => 1,
            "так же" or "все так же" or "без изменений" or "никаких изменений" or "не помогло" or "практика не помогла"
                or "мне не помогло" or "не стало легче" or "легче не стало" or "мне не стало легче" or "ничего не изменилось"
                or "same" or "the same" or "about the same" or "no change" or "didnt help" or "it didnt help" or "it did not help"
                or "not better" or "no better" or "it did not help me" or "it didnt help me" or "i feel the same" => 0,
            "тяжелее" or "стало тяжелее" or "хуже" or "стало хуже" or "мне хуже" or "мне тяжелее" or "мне стало хуже"
                or "мне стало тяжелее" or "стало еще хуже" or "еще хуже" or "worse" or "harder" or "a bit worse"
                or "i feel worse" or "even worse" or "much worse" or "it got worse" => -1,
            _ => null
        };
    }

    private static string? UpdatedPracticeFeedback(CompanionState state, int change)
    {
        string? practice = state.LastPractice ?? state.LastLaunchedPractice;
        if (practice is null)
        {
            return state.LastUnhelpfulPractice;
        }

        return change <= 0 ? practice : state.LastUnhelpfulPractice == practice ? null : state.LastUnhelpfulPractice;
    }

    private static bool IsTypedRecapCorrection(string text)
    {
        string normalized = text.Trim().TrimEnd('.', '!', '?', '…').Trim().ToLowerInvariant().Replace('ё', 'е');
        return normalized is "не совсем" or "не совсем так" or "not quite";
    }

    private CompanionReply RespondToUnclear(CompanionState previous)
    {
        CompanionState state = previous with { UnclearStreak = previous.UnclearStreak + 1 };
        return Reply(
            [CompanionSmallTalk.Unclear(state.UnclearStreak, english, _random)],
            state.UnclearStreak >= 2 ? EmotionReplies() : [],
            state,
            ParseEmotion(state.Emotion),
            ParseTheme(state.Theme));
    }

    /// <summary>Nothing to understand: it does not count as a turn, is not remembered as something said, and does not move the dialogue on.</summary>
    private CompanionReply RespondToNoise(CompanionState previous, string text, bool digits)
    {
        CompanionEmotion emotion = ParseEmotion(previous.Emotion);
        CompanionTheme? theme = ParseTheme(previous.Theme);

        // "1111" while the tension question is open: explain the scale instead of acting as if it were a story.
        if (digits && IsScaleQuestion(previous))
        {
            return Reply([CompanionSmallTalk.ScaleHelp(english)], RatingReplies(), previous, emotion, theme);
        }

        // A lone 0-10 number with no question open.
        if (digits && TryParseRating(text, out _))
        {
            return Reply([CompanionSmallTalk.NumberOutOfContext(english)], [], previous, emotion, theme);
        }

        CompanionState state = previous with { UnclearStreak = previous.UnclearStreak + 1 };
        return Reply(
            [CompanionSmallTalk.Noise(digits, state.UnclearStreak, english, _random)],
            state.UnclearStreak >= 2 ? EmotionReplies() : [],
            state,
            emotion,
            theme);
    }

    private CompanionReply Introduce(CompanionState previous, string name)
    {
        CompanionState state = previous with { UserName = name, Turns = previous.Turns + 1 };
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        return Reply([CompanionSmallTalk.Nice(name, emotion != CompanionEmotion.Unknown, english)], [], state, emotion, ParseTheme(state.Theme));
    }

    /// <summary>The person is not describing a feeling: greeting, thanks, "I don't know", "who are you?", "what should I do?".</summary>
    private CompanionReply RespondToQuestionRequest(
        CompanionState state,
        CompanionState previous,
        bool english,
        CompanionEmotion emotion,
        CompanionTheme? theme,
        bool rephrase)
    {
        if (previous.Protocol is { } protocol)
        {
            CompanionReply prompt = AskProtocol(state with { LastQuestionId = null }, emotion, theme);
            string? wording = rephrase ? CompanionProtocolContent.RephraseQuestion(protocol, previous.ProtocolStep, english) : null;
            string protocolLead = !rephrase
                ? CompanionSmallTalk.ProtocolRepeatLead(english)
                : wording is not null
                    ? CompanionSmallTalk.ProtocolRephraseLead(english)
                    : CompanionSmallTalk.ProtocolRephraseUnavailableLead(english);
            return prompt with { Messages = [protocolLead, wording ?? prompt.Messages[^1]] };
        }

        if (previous is not { QuestionPending: true, LastQuestion: { } question })
        {
            string message = rephrase
                ? CompanionSmallTalk.NoQuestionToRephrase(english)
                : CompanionSmallTalk.Repeat(null, english, _random);
            return Reply([message], [], state, emotion, theme);
        }

        string? alternate = rephrase ? CompanionDialogueContent.RephraseQuestion(previous.LastQuestionId, english) : null;
        CompanionState responseState = state with { AwaitingPostPracticeRating = previous.AwaitingPostPracticeRating };
        if (alternate is not null)
        {
            string rephraseLead = CompanionSmallTalk.RephraseLead(english, _random);
            return Reply([rephraseLead, alternate], [], responseState, emotion, theme);
        }

        string lead = rephrase ? CompanionSmallTalk.RephraseUnavailableLead(english) : CompanionSmallTalk.RepeatLead(english, _random);
        return Reply([lead, question], [], responseState, emotion, theme);
    }

    private CompanionReply RespondToConversationalMove(CompanionState previous, Utterance act, string text, SituationAnalysis single)
    {
        // "What is this, I'm so scared" is a feeling, not a request for a lesson: explain only topics we know.
        string? explanation = act == Utterance.AsksToExplain ? CompanionKnowledge.Explain(text, english) : null;
        if (act == Utterance.AsksToExplain && explanation is null && single.Emotion != CompanionEmotion.Unknown)
        {
            return RespondToStatement(previous, text, single);
        }

        CompanionState state = previous with
        {
            Turns = previous.Turns + 1,
            // "Hello" is not something the person told us: it must not bring the first practice offer one message closer.
            Greetings = act == Utterance.Greeting ? previous.Greetings + 1 : previous.Greetings,
            TurnsSinceOffer = Math.Min(previous.TurnsSinceOffer + 1, 99),
            AwaitingPostPracticeRating = false
        };
        state = UpdateCurrentContext(state, single);
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        CompanionTheme? theme = ParseTheme(state.Theme);

        // "yes" or "I don't know" to "how strong is it, 0 to 10?" is not an answer: help with the scale instead of moving on.
        if (act is Utterance.Yes or Utterance.No or Utterance.Acknowledge or Utterance.DontKnow && IsScaleQuestion(previous))
        {
            // "Not sure, maybe he is right" is something the person said, not a failed answer to the scale: answer what was said.
            if (WordCount(text) > 3)
            {
                return RespondToStatement(previous, text, single);
            }

            return Reply([CompanionSmallTalk.ScaleHelp(english)], RatingReplies(),
                state with { AwaitingPostPracticeRating = previous.AwaitingPostPracticeRating }, emotion, theme);
        }

        return act switch
        {
            Utterance.AsksToExplain => explanation is not null
                ? Reply([explanation], [], state, emotion, theme)
                : Reply([CompanionKnowledge.ExplainFallback(english)], CompanionKnowledge.TopicChips(english), state, emotion, theme),
            Utterance.AsksWhy => Reply([CompanionKnowledge.Why(emotion, english, HasRememberedSituation(state))], [], RememberMeaningfulContext(state, previous, text, single, emotion), emotion, theme),
            Utterance.AsksIfNormal => Reply([CompanionKnowledge.Normal(emotion, english)], [], RememberMeaningfulContext(state, previous, text, single, emotion), emotion, theme),
            Utterance.AsksForAdvice when (single.EmotionAttributedToOther || UtteranceClassifier.IsExplicitSupportOtherRequest(text))
                && !single.HasLoss && !single.MentionsTrauma && !state.GriefShared
                => RespondToSupportOtherPerson(state, previous, text, single, emotion, theme),
            Utterance.AsksForAdvice when emotion != CompanionEmotion.Unknown
                && (state.Goal != CompanionCaseContent.GoalVent || UtteranceClassifier.IsExplicitAdviceRequest(text))
                => RespondToAdvice(state, previous, text, single, emotion, theme),
            Utterance.Acknowledge => Reply([CompanionSmallTalk.Acknowledge(previous.QuestionPending, english, _random)], [], state, emotion, theme),
            Utterance.Reaction => Reply([CompanionSmallTalk.Reaction(text, UtteranceClassifier.IsSadReaction(text), english, _random)], [], state, emotion, theme),
            Utterance.Exclaims => Reply([CompanionSmallTalk.Exclaims(english, _random)], [], state, emotion, theme),
            Utterance.SharesGoodNews => Reply([CompanionSmallTalk.GoodNews(english, _random)], CompanionSmallTalk.GoodNewsReplies(english), state, emotion, theme),
            Utterance.SharesAchievement => Reply([CompanionSmallTalk.Congratulations(english, _random)], CompanionSmallTalk.GoodNewsReplies(english), state, emotion, theme),
            Utterance.AsksAboutApp => Reply([CompanionKnowledge.AboutApp(text, english)],
                [Choice("route:menu", "Мой маршрут", "My route"), Choice("route:week", "Моя неделя", "My week")], state, emotion, theme),
            Utterance.AsksForEntertainment => Reply([CompanionSmallTalk.Entertain(text, english, _random)], CompanionSmallTalk.CapabilityReplies(english), state, emotion, theme),
            Utterance.DeclinesPractice => HasUserContext(single)
                ? RespondToStatement(previous with { PracticesDeclined = true }, text, single)
                : Reply(
                    [CompanionDialogueContent.PracticesDeclinedReply(english)],
                    [CompanionActContent.Vent(english), CompanionActContent.Enough(english)],
                    state with { PracticesDeclined = true },
                    emotion,
                    theme),
            Utterance.Postpones => Reply([CompanionDialogueContent.Postponed(english)], [CompanionActContent.Continue(english), CompanionActContent.Enough(english)], state, emotion, theme),
            Utterance.AsksForOther => RespondToAskForOther(state, emotion, theme),
            Utterance.AsksHowAreYou => Reply([CompanionSmallTalk.HowAreYou(english, _random)], [], state, emotion, theme),
            Utterance.AsksName => Reply([CompanionSmallTalk.Name(english)], [], state with { NamePending = true }, emotion, theme),
            Utterance.AsksCapabilities => Reply([CompanionSmallTalk.Capabilities(english)], CompanionSmallTalk.CapabilityReplies(english), state, emotion, theme),
            Utterance.AsksToRepeat => RespondToQuestionRequest(state, previous, english, emotion, theme, rephrase: false),
            Utterance.AsksToRephrase => RespondToQuestionRequest(state, previous, english, emotion, theme, rephrase: true),
            Utterance.SkipsQuestion => AskNextQuestion(state, [CompanionSmallTalk.Skipped(english, _random)], emotion, theme),
            Utterance.Greeting => Reply([CompanionSmallTalk.GreetingReply(Hour(), english, _random, state.UserName)], [], state, emotion, theme),
            Utterance.Thanks => Reply(
                [CompanionSmallTalk.Thanks(state.UserName, english)],
                [CompanionActContent.Continue(english), CompanionActContent.Enough(english), .. JournalChipIfFitting(state, emotion)],
                state, emotion, theme),
            Utterance.Goodbye => Reply([CompanionSmallTalk.Goodbye(state.UserName, english)], JournalChipIfFitting(state, emotion), state, emotion, theme),
            Utterance.UnsureAboutFeelings => Reply(
                [CompanionActContent.UnsureAboutFeelings(english)],
                [],
                RememberMeaningfulContext(state, previous, text, single, emotion),
                emotion,
                theme),
            Utterance.DontKnow => RespondToDontKnow(state, previous, emotion, theme),
            Utterance.RefusesToTalk => Reply(
                [CompanionActContent.Refuses(english)],
                state.PracticesDeclined || UtteranceText.Normalize(text) is "не хочу продолжать" or "я не хочу продолжать"
                    or "dont want to continue" or "i dont want to continue" or "do not want to continue" or "i do not want to continue"
                    ? [CompanionActContent.TalkOther(english), CompanionActContent.Enough(english)]
                    : [CompanionActContent.BodyPractice(english), CompanionActContent.TalkOther(english), CompanionActContent.Enough(english)],
                (HasUserContext(single) ? RememberMeaningfulContext(state, previous, text, single, emotion) : state)
                    with { OfferedPrimary = null, OfferedAlternative = null, LastQuestionId = null, LastQuestion = null },
                emotion,
                theme),
            Utterance.AsksForAdvice => HasUserContext(single)
                ? ClarifyAdviceWithoutKnownFeeling(state, previous, text, single, emotion, theme)
                : HasRememberedSituation(previous)
                    ? Reply(
                        [CompanionCaseContent.AdviceDecisionQuestion(english)],
                        [],
                        state with { LastQuestionId = null },
                        emotion,
                        theme)
                    : Reply([CompanionActContent.Advice(english)], [], state, emotion, theme),
            Utterance.AsksAboutCompanion => Reply([CompanionActContent.AboutCompanion(english)], [], state, emotion, theme),
            Utterance.ComplainsAboutCompanion => RespondToComplaint(state, previous, text, single, emotion, theme),
            Utterance.ProvokesOrInsultsCompanion => Reply(
                [CompanionSmallTalk.Boundary(english, _random)],
                [CompanionActContent.Continue(english), CompanionActContent.Enough(english)],
                state,
                emotion,
                theme),
            Utterance.Yes => Reply([CompanionCaseContent.FollowUp(previous.LastQuestionId, yes: true, english) ?? CompanionActContent.YesProbe(english, _random)], [], ClearAnsweredContextRecall(state, previous.LastQuestionId), emotion, theme),
            Utterance.No when previous.LastQuestionId == "context_recall" => RejectContextRecall(state),
            Utterance.No => Reply([CompanionCaseContent.FollowUp(previous.LastQuestionId, yes: false, english) ?? CompanionActContent.NoProbe(english, _random)], [], state, emotion, theme),
            _ => CompanionReply.Empty(state)
        };
    }

    private CompanionReply RespondToDontKnow(CompanionState state, CompanionState previous, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (previous is { QuestionPending: true, LastQuestionId: PlanResultQuestionId })
        {
            string message = english ? "You can leave that question open. Would you like to talk about how it went?"
                : "Можно пока оставить этот вопрос. Хотите рассказать, как всё прошло?";
            return Reply([message], [], state with { LastQuestionId = null }, emotion, theme);
        }

        if (previous.Goal == CompanionCaseContent.GoalVent)
        {
            return Reply([CompanionActContent.DontKnowWhileListening(english)], [], state with { UnknownStreak = 0 }, emotion, theme);
        }

        bool soften = SoftenDontKnowAfterSpecificQuestion(previous);
        return Reply(
            [soften ? CompanionActContent.DontKnowAfterQuestion(english) : CompanionActContent.DontKnow(english)],
            soften ? [] : EmotionReplies(),
            state with { UnknownStreak = 0 },
            emotion,
            theme);
    }

    private CompanionReply RespondToAdvice(CompanionState state, CompanionState previous, string text, SituationAnalysis analysis, CompanionEmotion emotion, CompanionTheme? theme)
    {
        bool explicitRequest = UtteranceClassifier.IsExplicitAdviceRequest(text);
        if (analysis.HasLoss || state.GriefShared || analysis.MentionsTrauma
            || emotion == CompanionEmotion.Panic
            || (emotion == CompanionEmotion.Anxiety && analysis.IsIntense && analysis.HasBodySymptoms))
        {
            return RespondToStatement(previous, text, analysis);
        }

        bool newEvent = analysis.Event != CompanionEvent.None && state.Event != analysis.Event.ToString();
        state = RememberMeaningfulContext(state, previous, text, analysis, emotion);
        if (state.Goal == CompanionCaseContent.GoalVent && explicitRequest)
        {
            state = state with { Goal = CompanionCaseContent.GoalUnderstand, GoalAsked = true };
        }

        List<string> messages = [];
        string? quote = QuoteExtractor.Pick(text, analyzer, emotion);
        if (quote is not null && text.TrimEnd('.', '!', '?', '…', ' ') != quote)
        {
            messages.Add(CompanionDialogueContent.QuoteLine(quote, english, _random));
        }

        bool hasCurrentSituationContext = HasCurrentSituationContext(analysis);
        SituationAnalysis reflectionAnalysis = analysis;
        if (!hasCurrentSituationContext && ParseTheme(state.Theme) is { } rememberedTheme)
        {
            reflectionAnalysis = reflectionAnalysis with { Themes = [rememberedTheme] };
        }

        string reflection = CompanionContent.Reflection(reflectionAnalysis with { Emotion = emotion }, english, _random);
        if (newEvent && emotion != CompanionEmotion.Guilt
            && CompanionCaseContent.EventLine(analysis.Event, english, ParsePerson(state.Person)) is { } eventLine)
        {
            reflection = $"{reflection} {eventLine}";
        }

        messages.Add(reflection);
        messages.Add(CompanionKnowledge.WhatHelps(emotion, english, state.AvoidsBodyFocus));

        CompanionEvent eventToClarify = analysis.Event != CompanionEvent.None
            ? analysis.Event
            : !hasCurrentSituationContext
                ? CompanionCaseContent.ParseEvent(state.Event)
                : CompanionEvent.None;
        string? eventQuestionId = explicitRequest
            ? CompanionCaseContent.EventQuestionIdIfNew(eventToClarify, state.AskedQuestions)
            : null;
        if (eventQuestionId is not null && CompanionCaseContent.EventQuestion(eventQuestionId, english) is { } eventQuestion)
        {
            messages.Add(eventQuestion);
            state = state.WithAsked(eventQuestionId) with { LastQuestionId = eventQuestionId };
        }

        return Reply(
            messages,
            state.PracticesDeclined ? [CompanionActContent.Understand(english)]
                : [CompanionKnowledge.PracticeChip(english), CompanionActContent.Understand(english)],
            state,
            emotion,
            theme);
    }

    private CompanionReply ClarifyAdviceWithoutKnownFeeling(
        CompanionState state,
        CompanionState previous,
        string text,
        SituationAnalysis analysis,
        CompanionEmotion emotion,
        CompanionTheme? theme)
    {
        // Keep grief and trauma on the existing supportive route; a decision prompt can feel too instrumental there.
        if (analysis.HasLoss || state.GriefShared || analysis.MentionsTrauma || analysis.IsFlashback)
        {
            return RespondToStatement(previous, text, analysis);
        }

        state = RememberMeaningfulContext(state, previous, text, analysis, emotion);
        if (state.Goal == CompanionCaseContent.GoalVent && UtteranceClassifier.IsExplicitAdviceRequest(text))
        {
            state = state with { Goal = CompanionCaseContent.GoalUnderstand, GoalAsked = true };
        }

        string? eventQuestionId = CompanionCaseContent.EventQuestionIdIfNew(analysis.Event, state.AskedQuestions);
        if (eventQuestionId is not null && CompanionCaseContent.EventQuestion(eventQuestionId, english) is { } eventQuestion)
        {
            state = state.WithAsked(eventQuestionId) with { LastQuestionId = eventQuestionId };
            return Reply([eventQuestion], [], state, emotion, theme);
        }

        return Reply(
            [CompanionCaseContent.CurrentAdviceDecisionQuestion(english)],
            [],
            state with { LastQuestionId = null },
            emotion,
            theme);
    }

    private CompanionReply RespondToSupportOtherPerson(CompanionState state, CompanionState previous, string text, SituationAnalysis analysis, CompanionEmotion emotion, CompanionTheme? theme)
    {
        state = RememberMeaningfulContext(state, previous, text, analysis, emotion);
        return Reply([CompanionKnowledge.SupportOtherPerson(english)], [], state, emotion, theme);
    }

    private CompanionReply RespondToComplaint(CompanionState state, CompanionState previous, string text, SituationAnalysis analysis, CompanionEmotion emotion, CompanionTheme? theme)
    {
        bool correcting = UtteranceClassifier.IsUnderstandingCorrection(text);
        bool correctingRecalledContext = correcting && previous.LastQuestionId == "context_recall";
        if (correcting)
        {
            // Do not infer a rejected feeling again from recent text or leave the old offer ready to accept.
            previous = previous with
            {
                Emotion = nameof(CompanionEmotion.Unknown),
                EmotionExplicitlyCleared = true,
                FirstIntensity = null,
                LastIntensity = null,
                TopicFirstIntensity = null,
                Theme = correctingRecalledContext ? null : previous.Theme,
                Person = correctingRecalledContext ? null : previous.Person,
                Event = correctingRecalledContext ? null : previous.Event,
                Secondary = nameof(CompanionEmotion.Unknown),
                RecentTexts = [],
                FirstQuote = null,
                OfferedPrimary = null,
                OfferedAlternative = null,
                AwaitingPostPracticeRating = false,
                QuestionPending = false,
                LastQuestionId = null,
                LastQuestion = null,
                ContextNotes = correctingRecalledContext
                    ? previous.ContextNotes.Where(note => note.Turn != previous.LastRecalledContextTurn).ToArray()
                    : previous.ContextNotes,
                LastRecalledContextTurn = correctingRecalledContext ? 0 : previous.LastRecalledContextTurn
            };
            if (CompanionCaseContent.ParseGoal(text, asked: false) is { } correctedGoal)
            {
                previous = previous with { Goal = correctedGoal, GoalAsked = true };
            }

            state = UpdateCurrentContext(previous, analysis) with { Turns = state.Turns };
            emotion = ParseEmotion(state.Emotion);
        }

        if (!HasUserContext(analysis))
        {
            return Reply(
                [correcting ? CompanionActContent.NoProbe(english, _random) : CompanionActContent.Complaint(english)],
                correcting ? [] : [CompanionActContent.Vent(english), CompanionActContent.Understand(english), CompanionActContent.BodyPractice(english)],
                state,
                emotion,
                theme);
        }

        // When a complaint also contains a personal disclosure, answer the disclosure and keep the correction for the repair.
        CompanionReply contextual = RespondToStatement(previous, text, analysis, repairing: correcting);
        if (contextual.Messages.Count == 0)
        {
            return contextual;
        }

        return contextual with
        {
            Messages = [contextual.Messages[0], CompanionActContent.ComplaintAcknowledgement(english), .. contextual.Messages.Skip(1)]
        };
    }

    private CompanionState RememberMeaningfulContext(CompanionState state, CompanionState previous, string text, SituationAnalysis analysis, CompanionEmotion emotion)
    {
        // A personal question can also tell us what happened; keep that context for a relevant follow-up.
        string? quote = QuoteExtractor.Pick(text, analyzer, emotion);
        CompanionState updated = state with
        {
            RecentTexts = previous.WithText(text).RecentTexts,
            Emotion = emotion.ToString(),
            EmotionExplicitlyCleared = emotion == CompanionEmotion.Unknown && state.EmotionExplicitlyCleared,
            Theme = analysis.Themes.Count > 0 ? analysis.Themes[0].ToString() : state.Theme,
            Person = analysis.Persons is { Count: > 0 } persons ? persons[0].ToString() : state.Person,
            Secondary = analysis.Secondary == CompanionEmotion.Unknown ? state.Secondary : analysis.Secondary.ToString(),
            Event = analysis.Event == CompanionEvent.None ? state.Event : analysis.Event.ToString(),
            FirstQuote = state.FirstQuote ?? (analysis.MentionsTrauma || analysis.HasLoss ? null : quote)
        };

        return HasUserContext(analysis) && quote is not null && !analysis.MentionsTrauma && !analysis.HasLoss
            && (HasSpecificSituationContext(analysis) || (updated.Theme is null && updated.Person is null && updated.Event is null))
            ? updated.RememberContextNote(
                quote,
                analysis.Themes.Count > 0 ? analysis.Themes[0].ToString() : null,
                analysis.Persons is { Count: > 0 } contextPersons ? contextPersons[0].ToString() : null,
                analysis.Event == CompanionEvent.None ? null : analysis.Event.ToString())
            : updated;
    }

    private static bool HasUserContext(SituationAnalysis analysis) =>
        analysis.Emotion != CompanionEmotion.Unknown
        || HasCurrentSituationContext(analysis);

    private static bool HasRememberedSituation(CompanionState state) =>
        state.Theme is not null
        || state.Person is not null
        || state.Event is not null;

    private static bool HasSpecificSituationContext(SituationAnalysis analysis) =>
        analysis.Themes.Count > 0
        || analysis.Event != CompanionEvent.None
        || analysis.Persons is { Count: > 0 };

    private static bool HasCurrentSituationContext(SituationAnalysis analysis) =>
        HasSpecificSituationContext(analysis)
        || analysis.HasBodySymptoms
        || analysis.HasLoss
        || analysis.MentionsTrauma
        || analysis.IsFlashback
        || analysis.EmotionAttributedToOther
        || analysis.HasDelayableActionUrge;

    private static bool DeniesCurrentEvent(CompanionState state, SituationAnalysis analysis)
    {
        CompanionEvent current = CompanionCaseContent.ParseEvent(state.Event);
        return current != CompanionEvent.None && analysis.Event != current && analysis.NegatedEvents.Contains(current);
    }

    private static CompanionState UpdateCurrentContext(CompanionState state, SituationAnalysis analysis)
    {
        CompanionEmotion previousEmotion = ParseEmotion(state.Emotion);
        bool emotionWasCleared = (state.EmotionExplicitlyCleared && previousEmotion == CompanionEmotion.Unknown)
            || analysis.NegatedEmotions.Contains(previousEmotion)
            || analysis.EmotionAttributedToOther;
        CompanionEmotion emotion = analysis.Emotion != CompanionEmotion.Unknown
            ? analysis.Emotion
            : emotionWasCleared ? CompanionEmotion.Unknown : previousEmotion;

        CompanionState updated = state with
        {
            Emotion = emotion.ToString(),
            EmotionExplicitlyCleared = emotion == CompanionEmotion.Unknown && emotionWasCleared
        };

        if (!DeniesCurrentEvent(state, analysis))
        {
            return updated;
        }

        // A note for the corrected event could otherwise still match by person or theme alone.
        return updated with
        {
            Event = null,
            ActiveEpisodeTurn = null,
            FirstQuote = null,
            CheckedConclusion = null,
            SavedThoughtRecord = null,
            ContextNotes = state.ContextNotes
                .Where(note => state.ActiveEpisodeTurn is { } episode
                    ? note.EpisodeTurn != episode
                    : note.EpisodeTurn is not null || note.Event != state.Event || ContextMatchScore(note, state) < 0)
                .ToArray()
        };
    }

    /// <summary>A message this long that names no feeling is the person telling something the word lists did not catch: offer the choice of feelings
    /// right away instead of asking an open question that would make them tell it again (see docs/companion-understanding.md).</summary>
    private const int TellingWords = 8;

    private static int WordCount(string text) => text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries).Length;

    private bool TryCorrectPerson(CompanionState state, string text, out CompanionState corrected)
    {
        corrected = state;
        if (state.Person is null || text.Length == 0 || !char.IsLetter(text[0]))
        {
            return false;
        }

        var match = PersonCorrectionPattern().Match(UtteranceText.Normalize(text));
        if (!match.Success
            || analyzer.Analyze(match.Groups["rejected"].Value).Persons is not [var rejected]
            || rejected.ToString() != state.Person
            || analyzer.Analyze(match.Groups["replacement"].Value).Persons is not [var replacement]
            || rejected == replacement)
        {
            return false;
        }

        corrected = state with
        {
            Person = replacement.ToString(),
            FirstQuote = null,
            CheckedConclusion = null,
            SavedThoughtRecord = null,
            LastQuestionId = null,
            LastQuestion = null,
            LastRecalledContextTurn = 0,
            OfferedPrimary = null,
            OfferedAlternative = null,
            AwaitingPostPracticeRating = false,
            ContextNotes = state.ActiveEpisode is { } active
                ? state.ContextNotes.Select(note => note == active
                    ? note with { Person = replacement.ToString(), Text = text[..Math.Min(text.Length, 110)] }
                    : note).ToArray()
                : state.ContextNotes.Where(note => note.EpisodeTurn is not null || note.Person != state.Person
                    || note.Theme != state.Theme || note.Event != state.Event).ToArray()
        };
        return true;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:(?:нет )?не (?<rejected>\p{L}+) а (?<replacement>\p{L}+)|(?:no )?not (?:my )?(?<rejected>\p{L}+) but (?:my )?(?<replacement>\p{L}+))$")]
    private static partial System.Text.RegularExpressions.Regex PersonCorrectionPattern();

    private static readonly string[] ReturningReferenceMarkers =
    [
        "опять", "снова", "как раньше", "как тогда", "то же самое", "все так же", "ничего не изменилось", "до сих пор", "все еще", "так же",
        "again", "still", "same thing", "same as before", "as before", "nothing changed", "it happened again", "it's happening again", "it's back again"
    ];

    private static bool IsReturningReference(string text)
    {
        string normalized = new(text.Trim().ToLowerInvariant().Replace('ё', 'е')
            .Replace('’', (char)39)
            .Select(character => char.IsLetterOrDigit(character) || char.IsWhiteSpace(character) || character == (char)39 ? character : ' ')
            .ToArray());
        string[] words = normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 8)
        {
            return false;
        }

        string bounded = $" {string.Join(' ', words)} ";
        return ReturningReferenceMarkers.Any(marker => bounded.Contains($" {marker} ", StringComparison.Ordinal));
    }

    private static CompanionContextNote? FindEarlierContextNote(CompanionState state, out int[] competing)
    {
        bool hasSituation = HasRememberedSituation(state);
        var matches = state.ContextNotes
            .Where(note => note.Turn != state.LastRecalledContextTurn
                && (note.LastActiveTurn <= state.Turns - 2 || note.EpisodeTurn is not null))
            .Select(note => (Note: note, Score: ContextMatchScore(note, state)))
            .Where(match => hasSituation ? match.Score > 0 : match.Note is { Theme: not null } or { Person: not null } or { Event: not null })
            .OrderByDescending(match => match.Score)
            .ThenByDescending(match => match.Note.LastActiveTurn)
            .ThenByDescending(match => match.Note.Turn)
            .ToArray();

        competing = HasCompetingContexts(matches)
            ? matches.TakeWhile(match => match.Score == matches[0].Score).Select(match => match.Note.Turn).ToArray()
            : [];
        if (hasSituation)
        {
            CompanionContextNote? candidate = matches.FirstOrDefault().Note;
            return competing.Length == 0 && candidate?.LastActiveTurn <= state.Turns - 2 ? candidate : null;
        }

        return matches.Length == 0
            ? state.ContextNotes.LastOrDefault(note => note is { Theme: null, Person: null, Event: null }
                && note.LastActiveTurn <= state.Turns - 2 && note.Turn != state.LastRecalledContextTurn)
            : null;
    }

    private static CompanionContextNote? FindContextNoteForRecap(CompanionState state)
    {
        var matches = state.ContextNotes
            .Select(note => (Note: note, Score: ContextMatchScore(note, state)))
            .Where(match => match.Note.Turn < state.Turns
                && match.Note.Turn != state.LastRecalledContextTurn
                && (state.ActiveEpisodeTurn is null || match.Note.EpisodeTurn == state.ActiveEpisodeTurn)
                && match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Note.Turn)
            .ToArray();
        return HasCompetingContexts(matches) ? null : matches.FirstOrDefault().Note;
    }

    private static bool HasCompetingContexts((CompanionContextNote Note, int Score)[] ranked) =>
        ranked.Length > 1 && ranked.TakeWhile(match => match.Score == ranked[0].Score)
            .Select(match => (match.Note.EpisodeTurn, match.Note.Theme, match.Note.Person, match.Note.Event))
            .Distinct().Skip(1).Any();

    private static int ContextMatchScore(CompanionContextNote note, CompanionState state)
    {
        if ((note.Event is not null && state.Event is not null && note.Event != state.Event)
            || (note.Person is not null && state.Person is not null && note.Person != state.Person)
            || (note.Theme is not null && state.Theme is not null && note.Theme != state.Theme))
        {
            return -1;
        }

        int score = 0;
        if (note.Event is not null && note.Event == state.Event)
        {
            score += 4;
        }

        if (note.Person is not null && note.Person == state.Person)
        {
            score += 2;
        }

        if (note.Theme is not null && note.Theme == state.Theme)
        {
            score++;
        }

        return score == 0
            && note.Event is null && note.Person is null && note.Theme is null
            && state.Event is null && state.Person is null && state.Theme is null
                ? 1
                : score;
    }

    private static CompanionState ClearAnsweredContextRecall(CompanionState state, string? questionId) =>
        questionId == "context_recall" ? state with { LastQuestionId = null } : state;

    private CompanionReply RejectContextRecall(CompanionState state)
    {
        CompanionState next = StartNewTopic(state) with
        {
            ContextNotes = state.ContextNotes.Where(note => note.Turn != state.LastRecalledContextTurn).ToArray(),
            LastRecalledContextTurn = 0
        };
        string question = english ? "Got it. What's happening now?" : "Понял. Что происходит сейчас?";
        return Reply([question], [], next, CompanionEmotion.Unknown, null);
    }

    private CompanionReply RespondToStatement(CompanionState previous, string text, SituationAnalysis analysis, bool repairing = false)
    {
        bool firstStatement = previous.RecentTexts.Count == 0;
        bool messageProvidesContext = HasUserContext(analysis);
        bool namesSpecificSituation = HasSpecificSituationContext(analysis);
        CompanionState state = previous.WithText(text) with
        {
            TurnsSinceOffer = Math.Min(previous.TurnsSinceOffer + 1, 99),
            AwaitingPostPracticeRating = false
        };

        // A message that names no feeling continues the one we know; only when nothing is known yet are the recent messages read together.
        CompanionEmotion previousEmotion = ParseEmotion(previous.Emotion);
        bool previousEmotionWasNegated = analysis.NegatedEmotions.Contains(previousEmotion);
        bool emotionWasCleared = (previous.EmotionExplicitlyCleared && previousEmotion == CompanionEmotion.Unknown)
            || previousEmotionWasNegated
            || analysis.EmotionAttributedToOther;
        if (analysis.Emotion == CompanionEmotion.Unknown && analysis.NegatedEmotions.Count == 0 && !emotionWasCleared && previousEmotion == CompanionEmotion.Unknown)
        {
            SituationAnalysis recent = analyzer.Analyze(string.Join(' ', state.RecentTexts));
            analysis = analysis with { Emotion = recent.Emotion, Confidence = recent.Confidence, Secondary = recent.Secondary };
        }

        state = UpdateCurrentContext(state, analysis);
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        CompanionTheme? theme = analysis.Themes.Count > 0 ? analysis.Themes[0] : ParseTheme(state.Theme);
        CompanionPerson? person = analysis.Persons is { Count: > 0 } persons ? persons[0] : ParsePerson(state.Person);
        string? quote = QuoteExtractor.Pick(text, analyzer, emotion);

        state = state with
        {
            Theme = theme?.ToString(),
            Person = person?.ToString(),
            Secondary = analysis.Secondary.ToString(),
            UnknownStreak = emotion == CompanionEmotion.Unknown ? state.UnknownStreak + 1 : 0,
            FirstQuote = state.FirstQuote ?? (analysis.MentionsTrauma || analysis.HasLoss ? null : quote)
        };
        if (messageProvidesContext && quote is not null && !analysis.MentionsTrauma && !analysis.HasLoss
            && (namesSpecificSituation || (state.Theme is null && state.Person is null && state.Event is null)))
        {
            state = state.RememberContextNote(
                quote,
                analysis.Themes.Count > 0 ? analysis.Themes[0].ToString() : null,
                analysis.Persons is { Count: > 0 } currentPersons ? currentPersons[0].ToString() : null,
                analysis.Event == CompanionEvent.None ? null : analysis.Event.ToString());
        }

        analysis = analysis with { Emotion = emotion };

        // The case card: what happened is kept, and "when did this start?" is not asked of someone who has just said when.
        string? said = CompanionCaseContent.SaidPhrase(text);
        bool newEvent = analysis.Event != CompanionEvent.None && state.Event != analysis.Event.ToString();
        if (analysis.Event != CompanionEvent.None)
        {
            state = state with { Event = analysis.Event.ToString() };
        }

        if (emotion == CompanionEmotion.Anxiety && !state.AskedQuestions.Contains("worst_case"))
        {
            string words = UtteranceText.Normalize(text);
            if (words.StartsWith("я боюсь что ", StringComparison.Ordinal)
                || words.StartsWith("боюсь что ", StringComparison.Ordinal)
                || words.StartsWith("я переживаю что ", StringComparison.Ordinal)
                || words.StartsWith("i am afraid that ", StringComparison.Ordinal)
                || words.StartsWith("im afraid that ", StringComparison.Ordinal)
                || words.StartsWith("im worried that ", StringComparison.Ordinal))
            {
                state = state.WithAsked("worst_case");
            }
        }

        if (CompanionCaseContent.MentionsWhen(text) && !state.AskedQuestions.Contains("onset"))
        {
            state = state.WithAsked("onset");
        }

        // The person has already named a physical sensation, so do not later ask where they feel it.
        if (analysis.HasBodySymptoms && !state.AskedQuestions.Contains("body"))
        {
            state = state.WithAsked("body");
        }

        // The person has already said what happened (a real sentence with a topic or a person in it): do not ask "what happened?" as the next question.
        if (WordCount(text) >= 5 && (analysis.Themes.Count > 0 || analysis.Persons is { Count: > 0 }))
        {
            foreach (string id in new[] { "trigger", "what_happened" })
            {
                if (!state.AskedQuestions.Contains(id))
                {
                    state = state.WithAsked(id);
                }
            }
        }

        // Parroting a whole one-sentence message back sounds mechanical; a quote is for picking one sentence out of several.
        string? spoken = quote is not null && text.TrimEnd('.', '!', '?', '…', ' ') == quote ? null : quote;
        string heard = Listen(state, analysis, emotion, ParseEmotion(previous.Emotion), spoken, firstStatement);
        if (!firstStatement && text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= LongMessageWords)
        {
            heard = $"{CompanionSmallTalk.LongMessage(english, _random)} {heard}";
        }

        List<string> messages = [heard];
        if (newEvent && !analysis.HasLoss && emotion != CompanionEmotion.Guilt && CompanionCaseContent.EventLine(analysis.Event, english, person) is { } eventLine)
        {
            messages[0] = $"{heard} {eventLine}";
        }
        if (said is not null && emotion != CompanionEmotion.Guilt && !state.AskedQuestions.Contains("said"))
        {
            messages[0] = $"{messages[0]} {CompanionCaseContent.SaidLine(said, english, _random)}";
            state = state.WithAsked("said");
        }

        bool urgent = emotion == CompanionEmotion.Panic
            || (emotion == CompanionEmotion.Anxiety && analysis.IsIntense && analysis.HasBodySymptoms);
        if (urgent && state.PracticesDeclined)
        {
            return Reply(messages, [], state with { OfferedPrimary = null, OfferedAlternative = null }, emotion, theme);
        }

        if (urgent && analysis.IsFlashback)
        {
            // A relived memory is not answered with "it sounds like panic": first the past is named as past, then the way back.
            return Offer(state, [CompanionDialogueContent.FlashbackBridge(english)], analysis, emotion, theme, calming: false);
        }

        if (urgent)
        {
            string bridge = CompanionDialogueContent.UrgentBridge(english);
            // The panic reflection already says "help the body first": saying it twice in one reply sounds like a loop.
            if (!heard.Contains(bridge[..20], StringComparison.Ordinal))
            {
                messages.Add(bridge);
            }

            return Offer(state, messages, analysis, emotion, theme, calming: false);
        }

        // A hard event (abuse, an assault, an accident, war) is met once with thanks and no probing; a death is grief and goes its own way.
        if (analysis.MentionsTrauma && !analysis.HasLoss && !state.TraumaAcknowledged)
        {
            return AcknowledgeTrauma(state, emotion, theme);
        }

        if (!state.ProfessionalHelpNoted && state.ContentTurns >= 2 && emotion is CompanionEmotion.Sadness or CompanionEmotion.Exhaustion or CompanionEmotion.Anxiety or CompanionEmotion.Overthinking && NeedsProfessionalNote(string.Join(' ', state.RecentTexts)))
        {
            messages.Add(CompanionDialogueContent.ProfessionalHelpNote(english));
            return Reply(messages, [], state with { ProfessionalHelpNoted = true }, emotion, theme);
        }

        // After a death there is nothing to measure and nothing to fix: no scale, no practice, just company, until a different feeling shows up.
        bool newTopic = analysis.Themes.Count > 0 && !analysis.HasLoss || analysis.Persons is { Count: > 0 } && !analysis.HasLoss && emotion == CompanionEmotion.Unknown;
        bool griefFeeling = emotion is CompanionEmotion.Sadness or CompanionEmotion.Loneliness or CompanionEmotion.Guilt || (emotion == CompanionEmotion.Unknown && !newTopic);
        if (analysis.HasLoss || (state.GriefShared && griefFeeling && !state.EmotionExplicitlyCleared))
        {
            return RespondToGrief(state with { GriefShared = true, Emotion = CompanionEmotion.Sadness.ToString() }, theme, newLoss: analysis.HasLoss && !previous.GriefShared);
        }

        if (state.PauseQuestions && !repairing)
        {
            return ListenWithoutPrompt(state, text, emotion, theme);
        }

        if (repairing)
        {
            messages.Add(CompanionActContent.NoProbe(english, _random));
            return Reply(messages, [], state, emotion, theme);
        }

        // A topic that keeps coming back is counted once per chat, and the third chat on it in a month is named as a repeat: an observation and
        // a question, with the way to look under it. Not in panic, a flashback or grief (those have returned above).
        if (state.TopicCounted is null && RecurringTopics.Key(theme, person) is { } topic)
        {
            state = state with { TopicCounted = topic };
            if (analysis.Emotion is not (CompanionEmotion.Unknown or CompanionEmotion.Panic)
                && (analysis.Persons is { Count: > 0 } || analysis.Themes.Count > 0 && person is null)
                && !analysis.EmotionAttributedToOther && !analysis.MentionsTrauma && !state.GriefShared
                && state.Goal != CompanionCaseContent.GoalVent)
            {
                string pattern = $"pattern:{topic}:{analysis.Emotion}";
                state = state with { PatternCounted = pattern };
                int occurrences = _earlierTopicChats.GetValueOrDefault(pattern);
                if (!state.PatternNoted && occurrences >= RecurringTopics.EarlierChatsForPattern
                    && RecurringTopics.Label(topic, english) is { } area)
                {
                    string feeling = CompanionContent.EmotionName(analysis.Emotion, english);
                    messages.Add(english
                        ? $"“{area}” and {feeling} have come up together in {occurrences + 1} chats. Do these situations feel connected?"
                        : $"Тема «{area}» и чувство «{feeling}» встречаются уже в {occurrences + 1}-м нашем разговоре за месяц. Видите связь между этими ситуациями?");
                    return Reply(messages, [
                        new(ChatQuickReplyKinds.Act, english ? "Explore" : "Разобраться", "pattern:yes"),
                        new(ChatQuickReplyKinds.Act, english ? "Different situations" : "Это разные ситуации", "pattern:no")
                    ], state with { PatternNoted = true, LastQuestionId = "pattern" }, emotion, theme);
                }
            }
            if (!state.PatternNoted && state.Goal != CompanionCaseContent.GoalVent
                && _earlierTopicChats.TryGetValue(topic, out int earlier) && earlier >= RecurringTopics.EarlierChatsForPattern
                && RecurringTopics.Label(topic, english) is { } label)
            {
                messages.Add(CompanionDialogueContent.PatternNoticed(label, earlier + 1, english));
                List<ChatQuickReply> chips = state.ProtocolOffered ? [] : [CompanionProtocolContent.DeeperChip(english)];
                return Reply(messages, chips, state with { PatternNoted = true, ProtocolOffered = true }, emotion, theme);
            }
        }

        // The person has decided on a step: back it, and do not answer it with a practice offer.
        if (!firstStatement && state.ContentTurns >= 2 && !state.HasPendingStep && state.OpenPlan is null
            && !state.AskedQuestions.Contains("plan") && CompanionCaseContent.StatesAPlan(text))
        {
            return Reply([CompanionCaseContent.PlanReply(english)], [], (state with { TurnsSinceOffer = 0, NewPlan = ClipPlan(text) }).WithAsked("plan"), emotion, theme);
        }

        // Do not infer the user's emotion from a feeling explicitly attributed to someone else.
        if (emotion == CompanionEmotion.Unknown && analysis.EmotionAttributedToOther && state.Goal != CompanionCaseContent.GoalVent)
        {
            if (state.AskedQuestions.Contains("other_feeling"))
            {
                return AskNextQuestion(state, messages, emotion, theme);
            }

            messages.Add(CompanionDialogueContent.OtherEmotionPrompt(english));
            return Reply(messages, [], state.WithAsked("other_feeling") with { LastQuestionId = "other_feeling" }, emotion, theme);
        }

        // A return cue may name the same situation; reuse only an anchor whose tags match and do not conflict.
        if (!HasUserContext(analysis) && IsReturningReference(text))
        {
            CompanionContextNote? contextRecallNote = FindEarlierContextNote(state, out int[] competing);
            if (contextRecallNote is not null)
            {
                return Reply(
                    [CompanionActContent.ContextRecall(contextRecallNote.Text, english)],
                    [],
                    state with { LastRecalledContextTurn = contextRecallNote.Turn, LastQuestionId = "context_recall" },
                    emotion,
                    theme);
            }

            if (competing.Length > 0)
            {
                return Reply([CompanionActContent.ClarifyRecalledSituation(english)], [],
                    state with { LastQuestionId = EpisodeQuestionId, PendingEpisodeTurns = competing }, emotion, theme);
            }
        }

        // A proposal needs only enough words for the guesser to judge; the open choice waits for a real story or a second unclear message.
        if (emotion == CompanionEmotion.Unknown
            && !analysis.EmotionAttributedToOther
            && emotionGuesser?.Guess(text) is { } guess
            && !analysis.NegatedEmotions.Contains(guess.Emotion))
        {
            messages.Add(CompanionDialogueContent.GuessPrompt(guess.Emotion, english));
            return Reply(messages, EmotionReplies(guess.Emotion), state with { UnknownStreak = 0 }, emotion, theme);
        }

        if (emotion == CompanionEmotion.Unknown && !analysis.EmotionAttributedToOther && (state.UnknownStreak >= 2 || WordCount(text) >= TellingWords))
        {
            messages.Add(CompanionDialogueContent.EmotionPrompt(english));
            return Reply(messages, EmotionReplies(), state with { UnknownStreak = 0 }, emotion, theme);
        }

        bool known = emotion != CompanionEmotion.Unknown;
        bool venting = state.Goal == CompanionCaseContent.GoalVent;

        if (!state.ScaleAsked && state.ContentTurns >= 2 && known && !venting)
        {
            messages.Add(CompanionDialogueContent.ScaleQuestion(english));
            return Reply(messages, RatingReplies(), state with { ScaleAsked = true }, emotion, theme);
        }

        // Once the situation is clear, ask what the person wants from this talk instead of guessing: the rest of the chat follows the answer.
        if (!state.GoalAsked && state.ContentTurns >= 3 && known)
        {
            messages.Add(CompanionCaseContent.GoalQuestion(english));
            return Reply(messages, CompanionCaseContent.GoalChips(english), state with { GoalAsked = true, LastQuestionId = CompanionCaseContent.GoalQuestionId }, emotion, theme);
        }

        // Listening remains the chosen goal until the person asks for another kind of support.
        if (venting)
        {
            return state.Turns % 2 == 0 ? Reply(messages, [], state, emotion, theme) : AskOpen(state, messages, emotion, theme);
        }

        if (known && state.ContentTurns >= 4 && state.Turns - state.LastRecapTurn >= (state.Goal == CompanionCaseContent.GoalUnderstand ? 3 : RecapEveryTurns))
        {
            CompanionContextNote? recapContextNote = FindContextNoteForRecap(state);
            messages.Add(CompanionActContent.Recap(
                emotion,
                theme,
                person,
                state.CurrentTopicFirstIntensity,
                state.CurrentTopicLastIntensity,
                english,
                recapContextNote?.Text,
                state.Goal));
            return Reply(messages, CompanionActContent.RecapReplies(english), state with
            {
                LastRecapTurn = state.Turns,
                LastQuestionId = "recap",
                LastRecalledContextTurn = recapContextNote?.Turn ?? state.LastRecalledContextTurn
            }, emotion, theme);
        }

        if (known && state.ContentTurns >= 3 && state.TurnsSinceOffer >= 3)
        {
            return Offer(state, messages, analysis, emotion, theme, calming: false);
        }

        // A callback must not resurface a trauma or loss disclosure, even if FirstQuote was already set earlier in this chat.
        if (known && state.ContentTurns >= 5 && !state.CallbackAsked && !state.TraumaAcknowledged && !state.GriefShared && state.FirstQuote is { } first)
        {
            messages.Add(CompanionActContent.Callback(first, english));
            return Reply(messages, [], state with { CallbackAsked = true }, emotion, theme);
        }

        // A long message that carries a lot is met with company, not with the next question, every other time.
        if (!firstStatement && WordCount(text) >= 25 && state.Turns % 2 == 1 && emotion != CompanionEmotion.Unknown)
        {
            messages.Add(CompanionCaseContent.HoldSpace(english, _random));
            return Reply(messages, [], state, emotion, theme);
        }

        return AskNextQuestion(state, messages, emotion, theme);
    }

    // Both the screen and the service can recognize urgent input without consulting stored history.
    public static bool IsCrisisInput(ICrisisDetector detector, bool english, CompanionInput input) => input switch
    {
        CompanionInput.FreeText text => IsCrisisWithoutAnalysis(detector, english, text.Value.Trim()),
        CompanionInput.ThoughtRecord record =>
            IsCrisisWithoutAnalysis(detector, english, record.Situation)
            || IsCrisisWithoutAnalysis(detector, english, record.Conclusion)
            || (record.LaterEvent is { } laterEvent && IsCrisisWithoutAnalysis(detector, english, laterEvent))
            || (record.LaterConclusion is { } laterConclusion && IsCrisisWithoutAnalysis(detector, english, laterConclusion)),
        CompanionInput.QuickReply { Reply.Kind: ChatQuickReplyKinds.Act, Reply.Payload: { } payload }
            when payload.StartsWith("say:", StringComparison.Ordinal) => IsCrisisWithoutAnalysis(detector, english, payload["say:".Length..]),
        _ => false
    };

    private static bool IsCrisisWithoutAnalysis(ICrisisDetector detector, bool english, string text) =>
        detector.IsCrisis(text)
        || (!english && UtteranceClassifier.TryFixLayout(text) is { } mapped && detector.IsCrisis(mapped));

    public static string? CrisisMessageFor(CompanionInput input, ICrisisDetector detector, bool english)
    {
        if (input is not CompanionInput.FreeText { Value: { } text })
        {
            return null;
        }

        string otherSpeech = ReportedCrisisSpeech().IsMatch(text)
            ? UtteranceText.WithoutQuotedSpeech(text)
            : IndirectCrisisSpeech().Replace(text, string.Empty);
        if (otherSpeech == text || IsCrisisWithoutAnalysis(detector, english, otherSpeech)
            || !IsCrisisWithoutAnalysis(detector, english, text))
        {
            return null;
        }

        return english
            ? "Someone else's message can be alarming. I'll open urgent help, where you can find support for helping them."
            : "Такое сообщение от близкого может напугать. Я открою раздел срочной помощи, где можно найти поддержку и узнать, как помочь человеку.";
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\b(?:друг|подруга|мама|папа|брат|сестра|он|она)\s+(?:мне\s+)?(?:написал\w*|сказал\w*)\s*[: ,]*[«“""]|\b(?:friend|mother|father|brother|sister|he|she|they)\s+(?:texted(?: me)?|wrote(?: to me)?|said|told me)\s*[: ,]*[«“""]", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex ReportedCrisisSpeech();

    // Keep independently stated first-person danger visible to the crisis detector.
    private const string ReportedClauseEnd = @"(?=[.!?;\r\n]|\s*(?:,\s*)?(?:and|but|а|и|но)\s+(?:i|я|мне)\b|$)";
    [System.Text.RegularExpressions.GeneratedRegex(
        @"\b(?:друг|подруга|мама|папа|брат|сестра|он|она)\s+(?:мне\s+)?(?:написал\w*|сказал\w*)\s*,\s*что\s+(?:(?:он|она)\s+)?(?:хочет|собирается|не хочет)\b[^.!?;\r\n]*?" + ReportedClauseEnd
        + @"|\b(?:friend|mother|father|brother|sister|he|she|they)\s+(?:texted(?: me)?|wrote(?: to me)?|said|told me)\s+that\s+(?:he|she|they)\s+[^.!?;\r\n]*?" + ReportedClauseEnd,
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
    private static partial System.Text.RegularExpressions.Regex IndirectCrisisSpeech();

    public static bool IsCrisisInput(ICrisisDetector detector, bool english, CompanionInput input, CompanionState? state, DateTime nowUtc) =>
        IsCrisisInput(detector, english, input) || (state is not null && IsCrisisContinuation(detector, english, state, input, nowUtc));

    internal static bool IsCrisisContinuation(ICrisisDetector detector, bool english, CompanionState state, CompanionInput input, DateTime nowUtc)
    {
        if (state.PreviousCrisisFragment is not { Length: > 0 and <= 512 } previous
            || state.PreviousCrisisFragmentAtUtc is not { } recordedAt
            || nowUtc < recordedAt || nowUtc - recordedAt > CrisisContinuationWindow
            || input is not CompanionInput.FreeText current)
        {
            return false;
        }

        // Keep internal sentence boundaries so unrelated clauses are not merged.
        string prefix = previous.TrimEnd(' ', '.', '…', '。');
        string continuation = current.Value.TrimStart();
        if (prefix.Length == 0 || continuation.Length == 0)
        {
            return false;
        }

        string separator = IsHan(prefix[^1]) && IsHan(continuation[0]) ? string.Empty : " ";
        return IsCrisisWithoutAnalysis(detector, english, $"{prefix}{separator}{continuation}");
    }

    private static bool IsHan(char character) => character is >= '\u3400' and <= '\u9FFF';

    private CompanionReply RespondToQuickReply(CompanionState state, ChatQuickReply reply)
    {
        if (reply.Kind != ChatQuickReplyKinds.Practice)
        {
            state = state with { LastIntensityAtUtc = null };
        }
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        CompanionTheme? theme = ParseTheme(state.Theme);

        switch (reply.Kind)
        {
            case ChatQuickReplyKinds.Practice when Enum.TryParse(reply.Payload, out TechniqueId id) && Enum.IsDefined(id):
                Guid launchId = Guid.NewGuid();
                DateTime startedAt = _time.GetUtcNow().UtcDateTime;
                int? baseline = state.LastIntensityAtUtc is { } ratedAt && startedAt >= ratedAt && startedAt - ratedAt <= PracticeBaselineWindow
                    ? state.LastIntensity
                    : null;
                return new CompanionReply(
                    [CompanionDialogueContent.PracticeStarted(english)],
                    [],
                    new DialogueAction(DialogueActionKind.StartTechnique, id, PracticeLaunchId: launchId),
                    state with
                    {
                        PendingPractice = id.ToString(),
                        PendingPracticeStartedUtc = startedAt,
                        PendingPracticeLaunchId = launchId,
                        PracticeBaseline = baseline,
                        LastIntensityAtUtc = null,
                        TurnsSinceOffer = 0
                    },
                    emotion,
                    theme);

            case ChatQuickReplyKinds.More:
                return Reply([CompanionDialogueContent.Question("more", english)], [], state with { TurnsSinceOffer = 0 }, emotion, theme);

            case ChatQuickReplyKinds.Rating when state.Protocol is not null && int.TryParse(reply.Payload, out int protocolRating):
                return ContinueProtocol(state, null, Math.Clamp(protocolRating, 0, 10));

            case ChatQuickReplyKinds.Rating when int.TryParse(reply.Payload, out int rating):
                return RespondToRating(state, Math.Clamp(rating, 0, 10), emotion, theme);

            case ChatQuickReplyKinds.Emotion when Enum.TryParse(reply.Payload, out CompanionEmotion picked) && Enum.IsDefined(picked):
                CompanionState pickedState = state with { Emotion = picked.ToString(), EmotionExplicitlyCleared = false, UnknownStreak = 0 };
                List<string> pickedMessages = [CompanionContent.Understood(picked, english)];
                return pickedState.Turns >= 2
                    ? Offer(pickedState, pickedMessages, new SituationAnalysis(picked, 1, false, false, []), picked, theme, calming: false)
                    : AskNextQuestion(pickedState, pickedMessages, picked, theme);

            case ChatQuickReplyKinds.CheckIn:
                return Reply([CompanionDialogueContent.CheckInResponse(reply.Payload ?? "other", english)], [], state, emotion, theme);

            case ChatQuickReplyKinds.Recap:
                return Reply(
                    [reply.Payload == "yes" ? CompanionActContent.RecapYes(english) : CompanionActContent.RecapNo(english)],
                    [],
                    state,
                    emotion,
                    theme);

            case ChatQuickReplyKinds.Act:
                return RespondToActChip(state, reply.Payload, emotion, theme);

            default:
                return CompanionReply.Empty(state);
        }
    }

    private CompanionReply RespondToActChip(CompanionState state, string? payload, CompanionEmotion emotion, CompanionTheme? theme)
    {
        switch (payload)
        {
            case { } key when key.StartsWith("later:", StringComparison.Ordinal) || key.StartsWith("route:", StringComparison.Ordinal)
                || key.StartsWith("role:", StringComparison.Ordinal):
                return GuideAction(state, key, emotion, theme);
            case "experiment:save" when state.ExperimentSummary is { } summary:
                return Reply([english ? "Saved. Ask “Recall my experiment” or “Forget my experiment”."
                    : "Сохранено. Можно написать «Напомни мой эксперимент» или «Забудь мой эксперимент»."],
                    [], state with { RememberedExperiment = summary, ExperimentSummary = null }, emotion, theme);
            case "pattern:yes" when state.LastQuestionId == "pattern":
                return Reply([english ? "What tends to happen just before you feel this way?"
                    : "Что обычно происходит прямо перед тем, как появляется это чувство?"], [],
                    state with { LastQuestionId = "chain-trigger", ProtocolOffered = true }, emotion, theme);
            case "pattern:no" when state.LastQuestionId == "pattern":
                return Reply([english ? "Understood. We can stay with this situation." : "Понял. Останемся с нынешней ситуацией."],
                    [], state with { LastQuestionId = null, PatternCounted = null }, emotion, theme);
            case "vent":
                return RespondToGoal(state, CompanionCaseContent.GoalVent);

            case "continue":
                return Reply([CompanionDialogueContent.Question("more", english)], [], state, emotion, theme);

            case { } goal when goal.StartsWith("goal:", StringComparison.Ordinal):
                return RespondToGoal(state, goal["goal:".Length..]);

            case "enough":
                return Reply([CompanionActContent.Goodbye(english)], [], state, emotion, theme);

            case "other":
                return AskForNewTopic(StartNewTopic(state));

            case "understand":
                return RespondToGoal(state, CompanionCaseContent.GoalUnderstand);

            case "practice":
                return Offer(state, [], new SituationAnalysis(emotion, 1, false, false,
                    theme is { } currentTheme ? [currentTheme] : [],
                    Event: CompanionCaseContent.ParseEvent(state.Event)), emotion, theme, calming: false, asked: true);

            case { } topic when topic.StartsWith("topic:", StringComparison.Ordinal):
                return CompanionKnowledge.ExplainById(topic["topic:".Length..], english) is { } explanation
                    ? Reply([explanation, CompanionActContent.OtherTopic(english)], [], state, emotion, theme)
                    : CompanionReply.Empty(state);

            case "body":
                return Offer(
                    state with { AvoidsBodyFocus = false },
                    [CompanionDialogueContent.UrgentBridge(english)],
                    new SituationAnalysis(emotion, 1, true, false, []),
                    emotion,
                    theme,
                    calming: true, asked: true);

            // An example phrase or a theme tapped inside an exercise answers it exactly as if it had been typed.
            case { } said when said.StartsWith("say:", StringComparison.Ordinal) && state.Protocol is not null:
                return ContinueProtocol(state, said["say:".Length..], null);

            case { } protocol when protocol.StartsWith("protocol:", StringComparison.Ordinal):
                return protocol == "protocol:stop"
                    ? StopProtocol(state, emotion, theme)
                    : StartProtocol(state, protocol["protocol:".Length..], emotion, theme);

            case "event:drop" when state is { EventCheckIn: true, OpenPlan: not null, QuestionPending: true, LastQuestionId: PlanQuestionId }:
                return DropEvent(state);
            case { } plan when state is { EventCheckIn: false, OpenPlan: not null, QuestionPending: true, LastQuestionId: PlanQuestionId }
                && (state.PlanEpisodeTurn is null || state.PlanEpisodeTurn == state.ActiveEpisodeTurn)
                && plan.StartsWith("plan:", StringComparison.Ordinal):
                return AnswerPlan(state, plan["plan:".Length..], emotion, theme);

            case { } plan when plan.StartsWith("plan:", StringComparison.Ordinal):
                return Reply([english ? "That plan question is no longer active. What would you like to talk about now?"
                    : "Этот вопрос о плане уже закрыт. О чём хотите поговорить сейчас?"], [], state, emotion, theme);

            case { } test when test is "test:phq9" or "test:gad7" or "test:pcl5":
                return new CompanionReply(
                    [CompanionProtocolContent.TestNudgeTransition(english)], [], new DialogueAction(DialogueActionKind.OpenTest, TestId: test["test:".Length..]), state, emotion, theme);

            case { } article when article.StartsWith("article:", StringComparison.Ordinal)
                && ArticleContent.Find(article["article:".Length..], english ? "en" : "ru") is not null:
                return new CompanionReply(
                    [CompanionProtocolContent.ArticleTransition(english)], [], new DialogueAction(DialogueActionKind.OpenArticle, ArticleId: article["article:".Length..]), state, emotion, theme);

            case "resource:test":
                return new CompanionReply(
                    [CompanionResourceContent.TestTransition(english)], [], new DialogueAction(DialogueActionKind.OpenTests), state, emotion, theme);

            case "resource:somatic":
                return new CompanionReply(
                    [CompanionResourceContent.SomaticTransition(english)], [], new DialogueAction(DialogueActionKind.OpenSomatic), state, emotion, theme);

            case "resource:prayer":
                return new CompanionReply(
                    [CompanionResourceContent.PrayerTransition(english)], [], new DialogueAction(DialogueActionKind.OpenPrayers), state, emotion, theme);

            case "resource:quotes":
                return new CompanionReply(
                    [CompanionResourceContent.QuotesTransition(english)], [], new DialogueAction(DialogueActionKind.OpenQuotes), state, emotion, theme);

            case "resource:test-history":
                return new CompanionReply(
                    [CompanionResourceContent.TestTransition(english)],
                    [],
                    new DialogueAction(DialogueActionKind.OpenTestHistory, TestId: CompanionResourceContent.StressTestId),
                    state,
                    emotion,
                    theme);

            case "journal:log":
                int? intensity = state.CurrentTopicLastIntensity ?? state.CurrentTopicFirstIntensity;
                if (intensity is null)
                {
                    return Reply([CompanionDialogueContent.ScaleQuestion(english)], RatingReplies(),
                        state with { ScaleAsked = true }, emotion, theme);
                }
                return new CompanionReply(
                    [CompanionResourceContent.JournalLoggedMessage(english)],
                    [],
                    new DialogueAction(
                        DialogueActionKind.LogMood,
                        MoodLevel: CompanionResourceContent.IntensityToMoodLevel(intensity),
                        Note: CompanionResourceContent.JournalNote(emotion, english)),
                    state with { JournalLogged = true },
                    emotion,
                    theme);

            default:
                return CompanionReply.Empty(state);
        }
    }

    private CompanionReply RespondToRating(CompanionState previous, int rating, CompanionEmotion emotion, CompanionTheme? theme)
    {
        CompanionState state = previous with
        {
            FirstIntensity = previous.FirstIntensity ?? rating,
            LastIntensity = rating,
            TopicFirstIntensity = previous.HasSwitchedTopic ? previous.TopicFirstIntensity ?? rating : null,
            LastIntensityAtUtc = previous.AwaitingPostPracticeRating ? null : _time.GetUtcNow().UtcDateTime,
            ScaleAsked = true,
            AwaitingPostPracticeRating = false
        };

        if (previous.AwaitingPostPracticeRating)
        {
            state = state with { LastPractice = null, PracticeBaseline = null };
            if (previous.PracticeBaseline is not { } reference)
            {
                return Reply([CompanionDialogueContent.PostPracticeFirstRating(rating, english)], [],
                    state with { LastQuestionId = PracticeFeedbackQuestionId }, emotion, theme);
            }

            state = state with { LastUnhelpfulPractice = UpdatedPracticeFeedback(previous, reference - rating), ImmediateEffect = reference - rating };
            if (rating < reference)
            {
                List<string> good = [CompanionDialogueContent.PostPracticeBetter(reference, rating, english)];
                if (previous.LastPractice is { } helpful && Enum.TryParse(helpful, out TechniqueId helpedId) && Enum.IsDefined(helpedId))
                {
                    // Said once per practice per chat; every drop is still counted.
                    if (!state.HelpedPractices.Contains(helpful))
                    {
                        good.Add(CompanionSmallTalk.Remembered(helpedId, english));
                    }

                    state = state with { HelpedPractices = [.. state.HelpedPractices, helpful] };
                }

                return Reply(good, [], state, emotion, theme);
            }

            if (rating == reference)
            {
                TechniqueId? alternative = new[] { state.OfferedAlternative, state.OfferedPrimary }
                    .Select(name => Enum.TryParse(name, out TechniqueId id) && Enum.IsDefined(id) ? (TechniqueId?)id : null)
                    .FirstOrDefault(candidate => candidate is { } id
                        && id.ToString() != previous.LastPractice
                        && (!state.AvoidsBodyFocus || !IsBodyFocusedPractice(id)));
                List<ChatQuickReply> choices = [];
                if (alternative is { } next)
                {
                    choices.Add(PracticeReply(next.ToString(), CompanionDialogueContent.AnotherPracticeLabel(english)));
                }
                choices.Add(new(ChatQuickReplyKinds.More, CompanionDialogueContent.TalkLabel(english)));
                return Reply(
                    [CompanionDialogueContent.PostPracticeSame(rating, english, alternative is not null)],
                    choices,
                    state,
                    emotion,
                    theme);
            }

            return Reply(
                [CompanionDialogueContent.PostPracticeWorse(reference, rating, english)],
                [CompanionActContent.Vent(english), CompanionActContent.Enough(english)],
                state,
                emotion,
                theme);
        }

        string? compared = previous.FirstIntensity is null && previous.PreviousIntensity is { } lastTime
            ? CompanionCaseContent.CompareWithLastTime(lastTime, rating, english)
            : null;
        SituationAnalysis analysis = new(emotion, 1, false, rating >= HighTension, []);
        if (rating >= HighTension)
        {
            return Offer(state, ComparedMessages(compared, CompanionDialogueContent.ScaleHigh(english)), analysis, emotion, theme, calming: true);
        }

        List<string> messages = ComparedMessages(compared, rating <= LowTension ? CompanionDialogueContent.ScaleLow(english) : CompanionDialogueContent.ScaleMedium(english));
        return state.ContentTurns >= 3 && state.TurnsSinceOffer >= 3 && emotion != CompanionEmotion.Unknown
            ? Offer(state, messages, analysis, emotion, theme, calming: false)
            : AskNextQuestion(state, messages, emotion, theme);
    }

    private static List<string> ComparedMessages(string? compared, string reaction) => compared is null ? [reaction] : [compared, reaction];

    private string Listen(CompanionState state, SituationAnalysis analysis, CompanionEmotion emotion, CompanionEmotion before, string? quote, bool firstStatement)
    {
        if (firstStatement)
        {
            string validation = analysis.Secondary != CompanionEmotion.Unknown && emotion != CompanionEmotion.Unknown
                ? CompanionActContent.Mixed(emotion, analysis.Secondary, english)
                : CompanionContent.Reflection(analysis with { Emotion = emotion }, english, _random);
            return quote is null ? validation : $"{CompanionDialogueContent.QuoteLine(quote, english, _random)} {validation}";
        }

        string ack = emotion != CompanionEmotion.Unknown && before != CompanionEmotion.Unknown && emotion != before && !CompanionSmallTalk.IsSameFamily(before, emotion) && !(state.Event is not null && CompanionSmallTalk.IsOneStory(before, emotion))
            ? CompanionSmallTalk.Shift(before, emotion, english)
            : emotion != CompanionEmotion.Unknown && state.Turns % 2 == 0
                ? CompanionSmallTalk.Validation(emotion, english, _random)
                : CompanionCaseContent.EventAcknowledgement(CompanionCaseContent.ParseEvent(state.Event), english, _random, ParsePerson(state.Person)) ?? CompanionDialogueContent.Acknowledgement(english, _random);
        if (state.UserName is not null && state.Turns % 3 == 0)
        {
            ack = CompanionSmallTalk.Address(state.UserName, ack);
        }

        if (quote is null || state.RecentTexts.Count % 2 != 0)
        {
            return ack;
        }

        return english ? $"“{quote}”. {ack}" : $"«{quote}». {ack}";
    }

    /// <summary>For someone who wants to be heard: an open invitation, never an interrogation.</summary>
    private CompanionReply AskOpen(CompanionState state, List<string> messages, CompanionEmotion emotion, CompanionTheme? theme)
    {
        string? id = !state.AskedQuestions.Contains("more") ? "more"
            : !state.AskedQuestions.Contains("open1") ? "open1"
            : !state.AskedQuestions.Contains("open2") ? "open2"
            : !state.AskedQuestions.Contains("open3") ? "open3"
            : null;
        if (id is null)
        {
            return Reply(messages, [], state with { LastQuestionId = null }, emotion, theme);
        }

        messages.Add(CompanionDialogueContent.Question(id, english));
        return Reply(messages, [], state.WithAsked(id) with { LastQuestionId = id }, emotion, theme);
    }

    private CompanionReply RespondToGoal(CompanionState previous, string goal)
    {
        CompanionEmotion emotion = ParseEmotion(previous.Emotion);
        CompanionTheme? theme = ParseTheme(previous.Theme);
        CompanionState state = previous with { Goal = goal, GoalAsked = true };
        switch (goal)
        {
            case CompanionCaseContent.GoalCalm:
                return Offer(state, [CompanionCaseContent.GoalCalmReply(english)], new SituationAnalysis(emotion, 1, false, false, []), emotion, theme, calming: true, asked: true);

            case CompanionCaseContent.GoalUnderstand:
                return AskNextQuestion(state, [CompanionCaseContent.GoalUnderstandReply(english)], emotion, theme);

            default:
                return Reply([CompanionCaseContent.GoalVentReply(english, _random)], [], state, emotion, theme);
        }
    }

    private CompanionReply AskNextQuestion(CompanionState state, List<string> messages, CompanionEmotion emotion, CompanionTheme? theme)
    {
        string? eventId = CompanionCaseContent.EventQuestionIdIfNew(CompanionCaseContent.ParseEvent(state.Event), state.AskedQuestions);
        string? personId = emotion == CompanionEmotion.Unknown ? null : CompanionActContent.TargetedQuestionId(emotion, ParsePerson(state.Person), state.AskedQuestions);
        // Someone ashamed of what they did to a child is asked about the child; the situation question is for what happened to them.
        string? id = emotion == CompanionEmotion.Unknown ? null : emotion == CompanionEmotion.Guilt ? personId ?? eventId : eventId ?? personId;
        id ??= CompanionDialogueContent.NextQuestionId(emotion, state.AskedQuestions, state.AvoidsBodyFocus);

        if (id is null)
        {
            return emotion == CompanionEmotion.Unknown
                ? Reply(messages, [], state, emotion, theme)
                : Offer(state, messages, new SituationAnalysis(emotion, 1, false, false, []), emotion, theme, calming: false);
        }

        messages.Add(CompanionDialogueContent.Question(id, english));
        return Reply(messages, [], state.WithAsked(id) with { LastQuestionId = id }, emotion, theme);
    }

    /// <summary>"Is there something else?" after an offer: the alternative that was kept back, or a fresh offer.</summary>
    private CompanionReply RespondToAskForOther(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (Enum.TryParse(state.OfferedAlternative, out TechniqueId alternative) && Enum.IsDefined(alternative))
        {
            if (state.OfferedAlternative == state.LastUnhelpfulPractice
                || (state.AvoidsBodyFocus && IsBodyFocusedPractice(alternative)))
            {
                return RespondToActChip(state with { OfferedAlternative = null }, "practice", emotion, theme);
            }

            List<ChatQuickReply> chips =
            [
                PracticeReply(alternative.ToString(), CompanionContent.StartLabel(alternative, english)),
                new ChatQuickReply(ChatQuickReplyKinds.More, CompanionContent.MoreLabel(english))
            ];
            return Reply(
                [CompanionDialogueContent.OtherOption(english), CompanionContent.OfferLine(alternative, english)],
                chips,
                state with { OfferedPrimary = alternative.ToString(), OfferedAlternative = null, TurnsSinceOffer = 0 },
                emotion,
                theme);
        }

        if (state.OfferedPrimary is not null)
        {
            return Reply(
                [CompanionDialogueContent.PracticeFitQuestion(english)],
                [],
                state with { OfferedPrimary = null, OfferedAlternative = null, TurnsSinceOffer = 0 },
                emotion,
                theme);
        }

        return Offer(state, [], new SituationAnalysis(emotion, 1, false, false, []), emotion, theme, calming: false, asked: true);
    }

    private static readonly string[] LongLastingCues = ["недель", "неделями", "месяцев", "месяцами", "уже месяц", "целый месяц", "годами", "много лет", "уже давно", "долго не", "weeks", "months", "for years", "for a long time"];

    /// <summary>It has lasted weeks, or the person names a diagnosis themselves ("I think it is depression"): once per chat, a calm word about talking to a professional.</summary>
    private static bool NeedsProfessionalNote(string recent)
    {
        string t = recent.ToLowerInvariant();
        return t.Contains("депресси", StringComparison.Ordinal) || t.Contains("depression", StringComparison.Ordinal) || LongLastingCues.Any(cue => t.Contains(cue, StringComparison.Ordinal));
    }

    private CompanionReply RespondToGrief(CompanionState state, CompanionTheme? theme, bool newLoss)
    {
        string opening = newLoss
            ? CompanionDialogueContent.Condolence(english)
            : CompanionDialogueContent.Acknowledgement(english, _random);
        List<string> messages = [opening, CompanionDialogueContent.GriefQuestion(english, state.Turns)];
        return Reply(messages, [], state, CompanionEmotion.Sadness, theme);
    }

    private CompanionReply Offer(
        CompanionState state,
        List<string> messages,
        SituationAnalysis analysis,
        CompanionEmotion emotion,
        CompanionTheme? theme,
        bool calming,
        bool asked = false)
    {
        if (state.PracticesDeclined && !asked)
        {
            if (messages.Count == 0)
            {
                messages.Add(CompanionDialogueContent.Question("more", english));
            }

            return Reply(messages, [], state with { OfferedPrimary = null, OfferedAlternative = null }, emotion, theme);
        }

        analysis = analysis with { AvoidsBodyFocus = analysis.AvoidsBodyFocus || state.AvoidsBodyFocus };

        bool equivalentCalmingOptions = calming
            && (!analysis.HasBodySymptoms || asked)
            && !analysis.AvoidsBodyFocus
            && emotion is not (CompanionEmotion.Panic or CompanionEmotion.Anxiety);
        IReadOnlyList<TechniqueId> suggestions = equivalentCalmingOptions
            ? [TechniqueId.Breathing, TechniqueId.Grounding]
            : [.. TechniqueSuggester.Recommend(analysis with { Emotion = emotion }).Select(item => item.Technique)];

        if (analysis.AvoidsBodyFocus)
        {
            suggestions = [.. suggestions.Where(suggestion => !IsBodyFocusedPractice(suggestion))];
            if (suggestions.Count == 0)
            {
                suggestions = [TechniqueId.ExternalOrientation];
            }
        }

        suggestions = BalancePracticeSuggestions(suggestions, equivalentCalmingOptions);
        if (emotion != CompanionEmotion.Panic && state.Reviews.Length > 0)
        {
            var outcomes = state.Reviews.Where(r => r.Emotion == emotion).GroupBy(r => r.Practice)
                .ToDictionary(g => g.Key, g => g.Take(3).ToArray());
            suggestions = [.. suggestions.Where(id => !outcomes.TryGetValue(id, out var rows)
                || (rows[0].Effect >= 0 && (rows.Length < 2 || rows[0].Effect + rows[1].Effect > 0)))];
            var best = suggestions.Where(id => outcomes.TryGetValue(id, out var rows) && rows.Count(r => r.Effect > 0) >= 2)
                .OrderByDescending(id => outcomes[id].Sum(r => r.Effect)).Cast<TechniqueId?>().FirstOrDefault();
            bool contradicted = Enum.TryParse(state.PreferredPractice, out TechniqueId global)
                && outcomes.TryGetValue(global, out var same) && same[0].Effect <= 0;
            state = state with { PreferredPractice = best?.ToString() ?? (contradicted ? null : state.PreferredPractice) };
        }
        if (state.LastUnhelpfulPractice is { } unhelpful)
        {
            suggestions = [.. suggestions.Where(suggestion => suggestion.ToString() != unhelpful)];
        }

        TechniqueId? preferredPractice = null;
        if (!state.PreferredMentioned && emotion != CompanionEmotion.Panic
            && Enum.TryParse(state.PreferredPractice, out TechniqueId preferred) && Enum.IsDefined(preferred)
            && (suggestions.Contains(preferred) || (preferred == TechniqueId.Grounding
                && emotion is CompanionEmotion.Anxiety or CompanionEmotion.Overthinking))
            && state.PreferredPractice != state.LastUnhelpfulPractice
            && (!(analysis.HasBodySymptoms || analysis.AvoidsBodyFocus) || !IsBodyFocusedPractice(preferred)))
        {
            suggestions = [preferred, .. suggestions.Where(s => s != preferred).Take(1)];
            preferredPractice = preferred;
        }

        if (suggestions.Count == 0)
        {
            messages.Add(CompanionDialogueContent.Question("more", english));
            return Reply(messages, [], state with { OfferedPrimary = null, OfferedAlternative = null }, emotion, theme);
        }

        suggestions = AvoidRepeatingPrimary(suggestions, state, equivalentCalmingOptions && preferredPractice is null);
        if (preferredPractice is { } previouslyHelpful && suggestions[0] == previouslyHelpful)
        {
            messages.Add($"{CompanionSmallTalk.PreferredNote(previouslyHelpful, english)} {CompanionContent.OfferLine(previouslyHelpful, english)}");
            state = state with { PreferredMentioned = true };
        }
        else
        {
            messages.Add(CompanionContent.OfferLine(suggestions[0], english));
        }

        List<ChatQuickReply> quick =
        [
            PracticeReply(suggestions[0].ToString(), CompanionContent.StartLabel(suggestions[0], english))
        ];
        if (suggestions.Count > 1)
        {
            quick.Add(PracticeReply(suggestions[1].ToString(), CompanionContent.AlternativeLabel(suggestions[1], english)));
        }

        // A complementary resource — a matching quote, the body explorer, a short test, calming audio — offered once per
        // chat, alongside the practice, never instead of it.
        if (state.OfferedResource is null)
        {
            switch (CompanionResourceSuggester.Suggest(emotion, calming))
            {
                case CompanionResourceKind.Quote when CompanionResourceSuggester.PickQuote(_quotes, emotion, _random) is { } quote:
                    messages.Add(CompanionResourceContent.QuoteLine(quote, english, _random));
                    quick.Add(CompanionResourceContent.MoreQuotesChip(english));
                    state = state with { OfferedResource = "quote" };
                    break;

                case CompanionResourceKind.Somatic when !analysis.AvoidsBodyFocus:
                    messages.Add(CompanionResourceContent.SomaticOffer(english));
                    quick.Add(CompanionResourceContent.SomaticChip(english));
                    state = state with { OfferedResource = "somatic" };
                    break;

                case CompanionResourceKind.Test when _recentStressTest is { } test:
                    messages.Add(CompanionResourceContent.TestResultOffer(test, _time.GetUtcNow().UtcDateTime, english));
                    quick.Add(CompanionResourceContent.TestHistoryChip(english));
                    state = state with { OfferedResource = "test" };
                    break;

                case CompanionResourceKind.Test:
                    messages.Add(CompanionResourceContent.TestOffer(english));
                    quick.Add(CompanionResourceContent.TestChip(english));
                    state = state with { OfferedResource = "test" };
                    break;

                case CompanionResourceKind.Prayer:
                    messages.Add(CompanionResourceContent.PrayerOffer(english));
                    quick.Add(CompanionResourceContent.PrayerChip(english));
                    state = state with { OfferedResource = "prayer" };
                    break;
            }
        }

        state = AddGuidedOffers(state, messages, quick, analysis, emotion);
        quick.Add(new ChatQuickReply(ChatQuickReplyKinds.More, CompanionContent.MoreLabel(english)));

        return Reply(
            messages,
            quick,
            state with
            {
                TurnsSinceOffer = 0,
                OfferedPrimary = suggestions[0].ToString(),
                OfferedAlternative = suggestions.Count > 1 ? suggestions[1].ToString() : null
            },
            emotion,
            theme);
    }

    private IReadOnlyList<TechniqueId> BalancePracticeSuggestions(IReadOnlyList<TechniqueId> suggestions, bool equivalentOptions)
    {
        if (!equivalentOptions || suggestions.Count < 2)
        {
            return suggestions;
        }

        // Only the broad calming pair has no case-specific clinical ranking; usage counts rotate that pair.
        return suggestions
            .Select((technique, index) => (Technique: technique, Index: index))
            .OrderBy(item => PracticeTryCount(item.Technique))
            .ThenBy(item => item.Index)
            .Select(item => item.Technique)
            .ToArray();
    }

    private static IReadOnlyList<TechniqueId> AvoidRepeatingPrimary(
        IReadOnlyList<TechniqueId> suggestions,
        CompanionState state,
        bool equivalentOptions)
    {
        // Rotation is only safe where the options are interchangeable; keep case-specific ranking and an explicitly helpful choice intact.
        if (!equivalentOptions || suggestions.Count < 2)
        {
            return suggestions;
        }

        TechniqueId? lastLaunchedPractice =
            Enum.TryParse(state.LastLaunchedPractice, out TechniqueId launched) && Enum.IsDefined(launched)
                ? launched
                : null;
        if (lastLaunchedPractice == suggestions[0])
        {
            TechniqueId[] reordered = [.. suggestions];
            (reordered[0], reordered[1]) = (reordered[1], reordered[0]);
            return reordered;
        }

        if (Enum.TryParse(state.OfferedPrimary, out TechniqueId previousPrimary)
            && Enum.IsDefined(previousPrimary)
            && Enum.TryParse(state.OfferedAlternative, out TechniqueId previousAlternative)
            && Enum.IsDefined(previousAlternative)
            && suggestions[0] == previousPrimary
            && suggestions.Contains(previousAlternative)
            && previousAlternative != lastLaunchedPractice)
        {
            return [previousAlternative, .. suggestions.Where(technique => technique != previousAlternative)];
        }

        return suggestions;
    }

    private int PracticeTryCount(TechniqueId technique) =>
        _techniqueTryCounts.TryGetValue(technique, out int count) ? Math.Max(0, count) : 0;

    private static bool IsBodyFocusedPractice(TechniqueId technique) =>
        technique is TechniqueId.Breathing or TechniqueId.CyclicSigh or TechniqueId.MuscleRelax
            or TechniqueId.BodyScan or TechniqueId.Flashback or TechniqueId.Anchor
            or TechniqueId.Grounding;

    private static CompanionReply Reply(
        List<string> messages,
        IReadOnlyList<ChatQuickReply> quick,
        CompanionState state,
        CompanionEmotion emotion,
        CompanionTheme? theme) =>
        new(messages, quick, null, state, emotion, theme);

    internal CompanionReply CrisisReply(CompanionState state, string? message = null)
    {
        CompanionState interrupted = EndProtocol(state) with
        {
            NamePending = false,
            Decision = null,
            PendingSituation = null,
            PreviousCrisisFragment = null,
            PreviousCrisisFragmentAtUtc = null,
            UnclearStreak = 0,
            AwaitingPostPracticeRating = false,
            PendingPractice = null,
            PendingPracticeStartedUtc = null,
            PendingPracticeLaunchId = null,
            PracticeBaseline = null,
            LastIntensityAtUtc = null,
            OfferedPrimary = null,
            OfferedAlternative = null,
            QuestionPending = false,
            LastQuestion = null,
            LastQuestionId = null,
            TurnsSinceOffer = 0
        };

        return new CompanionReply(
            [message ?? CompanionContent.Crisis(english)],
            [],
            new DialogueAction(DialogueActionKind.OpenCrisisHub),
            interrupted,
            ParseEmotion(interrupted.Emotion),
            null);
    }

    private static ChatQuickReply PracticeReply(string techniqueId, string label) =>
        new(ChatQuickReplyKinds.Practice, label, techniqueId);

    /// <summary>Offers to log the conversation to the journal — once per chat, and only once there is something to log
    /// (a recognised feeling with a tension value).</summary>
    private IReadOnlyList<ChatQuickReply> JournalChipIfFitting(CompanionState state, CompanionEmotion emotion) =>
        !state.JournalLogged && emotion != CompanionEmotion.Unknown && (state.CurrentTopicLastIntensity ?? state.CurrentTopicFirstIntensity) is not null
            ? [CompanionResourceContent.JournalChip(english)]
            : [];

    private static readonly IReadOnlyList<ChatQuickReply> RatingChips = Enumerable.Range(0, 11)
        .Select(n => n.ToString(System.Globalization.CultureInfo.InvariantCulture))
        .Select(label => new ChatQuickReply(ChatQuickReplyKinds.Rating, label, label))
        .ToArray();

    private static IReadOnlyList<ChatQuickReply> RatingReplies() => RatingChips;

    private IReadOnlyList<ChatQuickReply> EmotionReplies(CompanionEmotion? proposed = null)
    {
        List<ChatQuickReply> replies = CompanionContent.ClarifyChoices(english)
            .Select(c => new ChatQuickReply(ChatQuickReplyKinds.Emotion, c.Label, c.Emotion.ToString()))
            .ToList();
        if (proposed is not { } emotion)
        {
            return replies;
        }

        // The proposed feeling goes first, so one tap confirms it; a feeling that has no chip of its own (loneliness, getting started) gets one.
        int at = replies.FindIndex(r => r.Payload == emotion.ToString());
        ChatQuickReply chip = at >= 0
            ? replies[at]
            : new ChatQuickReply(ChatQuickReplyKinds.Emotion, Capitalize(CompanionContent.EmotionName(emotion, english)), emotion.ToString());
        if (at >= 0)
        {
            replies.RemoveAt(at);
        }

        replies.Insert(0, chip);
        return replies;
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static bool IsScaleQuestion(CompanionState state) =>
        state.AwaitingPostPracticeRating
        || (state.QuestionPending
        && state.LastQuestion is { } question
        && (question.Contains("от 0 до 10", StringComparison.Ordinal) || question.Contains("from 0 to 10", StringComparison.Ordinal)));

    // Open invitations still offer feeling choices after repeated uncertainty; a specific unanswered question should be easy to skip.
    private static bool SoftenDontKnowAfterSpecificQuestion(CompanionState state) =>
        state.QuestionPending
        && state.LastQuestionId is not null
        && state.LastQuestionId is not ("more" or "open1" or "open2" or "open3");

    /// <summary>"7", "7/10", "около 6", "about 4": a typed answer to the tension question. Anything longer is a story, not a number.</summary>
    private static bool TryParseRating(string text, out int rating)
    {
        rating = 0;
        System.Text.RegularExpressions.Match m = RatingPattern().Match(text.Trim());
        return m.Success && int.TryParse(m.Groups["n"].Value, out rating) && rating is >= 0 and <= 10;
    }

    [System.Text.RegularExpressions.GeneratedRegex(
        @"^(?:около|примерно|где-то|наверное|about|around|maybe)?\s*(?<n>\d{1,2})(?:\s*(?:/|из|out of)\s*10)?\s*[.!]*$",
        System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex RatingPattern();

    private static CompanionEmotion ParseEmotion(string? name) =>
        Enum.TryParse(name, out CompanionEmotion e) && Enum.IsDefined(e) ? e : CompanionEmotion.Unknown;

    private static CompanionTheme? ParseTheme(string? name) =>
        Enum.TryParse(name, out CompanionTheme t) && Enum.IsDefined(t) ? t : null;

    private static CompanionPerson? ParsePerson(string? name) =>
        Enum.TryParse(name, out CompanionPerson p) && Enum.IsDefined(p) ? p : null;
}
