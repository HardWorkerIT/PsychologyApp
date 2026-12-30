using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

/// <summary>
/// Guided exercises inside the chat. The companion does not only point to a practice: it can walk through checking a thought
/// (cognitive restructuring: belief, facts for and against, what you would tell a friend, a fairer wording, belief again) or solving a
/// problem (the task, options, the most doable one, the first step and when), one question at a time. A step decided on is remembered and
/// asked about in the next chat. Crisis words are checked before any of this, as everywhere.
/// </summary>
public sealed partial class CompanionDialogue
{
    private const int MaxProtocolNote = 300;
    private static readonly string[] StopCommands =
    [
        "стоп", "хватит", "не хочу", "не хочу продолжать", "давай не будем", "остановиться", "давай остановимся", "давай закончим", "отмена", "отменить",
        "stop", "enough", "not now", "dont want", "dont want to continue", "lets stop", "cancel", "end"
    ];

    private static readonly string[] StopCommandPhrases =
    [
        "не хочу продолжать упражнение", "не хочу проходить упражнение", "не хочу отвечать на этот вопрос", "не хочу отвечать на вопросы", "не хочу это упражнение",
        "стоп пожалуйста", "хватит пожалуйста", "давай не будем продолжать упражнение", "давай остановимся здесь", "давай закончим упражнение", "останови упражнение", "остановите упражнение", "остановить упражнение", "останови это", "отмени это", "прерви упражнение", "прервать упражнение", "прекрати упражнение", "прекрати это", "прекратить упражнение", "пропустить упражнение",
        "пропустить вопрос", "пропустить этот вопрос", "этот вопрос пропущу",
        "stop please", "cancel please", "lets stop here", "lets stop the exercise", "not now", "stop this exercise", "stop the exercise", "end this exercise", "end the exercise", "skip this exercise", "skip this question", "cancel this exercise", "cancel the exercise",
        "skip this question", "skip the question", "i dont want to continue this exercise", "i dont want to continue the exercise", "i dont want to answer this question",
        "i want to stop this exercise", "i need to stop this exercise", "lets stop this exercise"
    ];

    private static bool IsProtocolStopRequest(string text)
    {
        string lowered = text.Trim().ToLowerInvariant().Replace('ё', 'е')
            .Replace("'", string.Empty, StringComparison.Ordinal)
            .Replace("’", string.Empty, StringComparison.Ordinal);
        string words = string.Concat(lowered.Select(character => char.IsLetterOrDigit(character) || char.IsWhiteSpace(character) ? character : ' '));
        string normalized = string.Join(" ", words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return StopCommands.Any(command => normalized == command)
            || StopCommandPhrases.Any(command => normalized == command || normalized.StartsWith(command + " ", StringComparison.Ordinal));
    }

    private static bool? ReadProtocolQuestion(string text) => UtteranceText.Normalize(text) switch
    {
        "можно пропустить этот вопрос" or "можно пропустить вопрос" or "пропустить этот вопрос" or "пропустить вопрос"
            or "can i skip this question" or "can i skip the question" or "skip this question" or "skip the question" => true,
        "что значит этот вопрос" or "что означает этот вопрос" or "поясни этот вопрос" or "зачем этот вопрос"
            or "what does this question mean" or "what do you mean by this question" or "why this question" => false,
        _ => null
    };

    private CompanionReply ExplainProtocolQuestion(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme, bool skip)
    {
        if (skip && state.Protocol == CompanionProtocolContent.Think && state.ProtocolStep is >= 2 and <= 4)
        {
            return AskProtocol(state with
            {
                Turns = state.Turns + 1,
                ProtocolStep = state.ProtocolStep + 1,
                ProtocolNotes = [.. state.ProtocolNotes, string.Empty]
            }, emotion, theme);
        }

        string explanation = skip
            ? english
                ? "This step needs an answer to continue. You can stop the exercise here."
                : "Чтобы продолжить, на этом шаге нужен ответ. Можно завершить упражнение здесь."
            : (state.Protocol, state.ProtocolStep) switch
            {
                (CompanionProtocolContent.Think, 0) => english
                    ? "Write the thought as it came to you, in one short sentence."
                    : "Запишите саму мысль так, как она прозвучала у вас в голове. Достаточно одного предложения.",
                _ => english
                    ? "A brief answer in your own words is enough. Here is the current step again."
                    : "Достаточно короткого ответа своими словами. Вот текущий шаг."
            };
        CompanionReply prompt = AskProtocol(state, emotion, theme);
        return prompt with { Messages = [explanation, .. prompt.Messages] };
    }

    /// <summary>Checking a thought fits feelings driven by a thought; problem solving fits a situation that can be acted on.</summary>
    private string? FittingProtocol(CompanionState state, SituationAnalysis analysis, CompanionEmotion emotion)
    {
        if (state.ProtocolOffered || analysis.IsFlashback || analysis.HasLoss || state.GriefShared || emotion == CompanionEmotion.Panic)
        {
            return null;
        }

        // After a hard event was mentioned, the beliefs it left matter more than one passing thought.
        if (state.TraumaAcknowledged)
        {
            return CompanionTraumaContent.Impact;
        }

        // A quarrel, too much work or a lost job ask for a plan; fear of an exam, a failure or a betrayal mostly live in what one tells oneself.
        bool actionable = Enum.TryParse(state.Event, out CompanionEvent happened)
            && Enum.IsDefined(happened)
            && happened is CompanionEvent.Conflict or CompanionEvent.Overload or CompanionEvent.JobLoss;
        if (emotion == CompanionEmotion.Procrastination || (actionable && emotion is not (CompanionEmotion.Guilt or CompanionEmotion.Overthinking)))
        {
            return CompanionProtocolContent.Solve;
        }

        return emotion is CompanionEmotion.Anxiety or CompanionEmotion.Overthinking or CompanionEmotion.Guilt or CompanionEmotion.Sadness or CompanionEmotion.Resentment
            ? CompanionProtocolContent.Think
            : null;
    }

    /// <summary>Extra chips for an offer: a guided exercise, a questionnaire when heavy days keep coming back, an article. Each once per chat.</summary>
    private CompanionState AddGuidedOffers(CompanionState state, List<string> messages, List<ChatQuickReply> quick, SituationAnalysis analysis, CompanionEmotion emotion)
    {
        if (FittingProtocol(state, analysis, emotion) is { } protocol)
        {
            quick.Add(protocol switch
            {
                CompanionProtocolContent.Think => CompanionProtocolContent.ThinkChip(english),
                CompanionTraumaContent.Impact => CompanionTraumaContent.Choices(english)[0],
                _ => CompanionProtocolContent.SolveChip(english)
            });
            // Guilt, sadness and loneliness often rest on a thought about oneself: next to checking the thought, the person may look at what lies under it.
            if (protocol == CompanionProtocolContent.Think && emotion is CompanionEmotion.Guilt or CompanionEmotion.Sadness or CompanionEmotion.Loneliness)
            {
                quick.Add(CompanionProtocolContent.DeeperChip(english));
            }

            state = state with { ProtocolOffered = true };
        }

        if (!state.TestSuggested && _recentHeavyChats >= HeavyChatsForTest
            && CompanionProtocolContent.TestFor(emotion, analysis.IsFlashback) is { } testId && !_recentlyTakenTests.Contains(testId))
        {
            string name = CompanionProtocolContent.TestName(testId);
            messages.Add(CompanionProtocolContent.TestNudge(name, english));
            quick.Add(CompanionProtocolContent.TestNudgeChip(testId, name, english));
            state = state with { TestSuggested = true };
        }

        // In panic the fewer choices the better, and the body article is already offered with the somatic chip.
        if (!state.ArticleOffered && emotion != CompanionEmotion.Panic && CompanionProtocolContent.ArticleFor(emotion, analysis.IsFlashback) is { } articleId
            && ArticleContent.Find(articleId, english ? "en" : "ru") is { } article)
        {
            quick.Add(CompanionProtocolContent.ArticleChip(article, english));
            state = state with { ArticleOffered = true };
        }

        return state;
    }

    private CompanionReply StartProtocol(CompanionState state, string protocol, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (protocol == CompanionProtocolContent.Review)
        {
            return CompanionReply.Empty(state);
        }
        if (protocol == CompanionProtocolContent.Experiment && (state.HasPendingStep || state.OpenPlan is not null))
        {
            return Reply([english ? "You already have an open step. I'll keep it in place."
                : "У вас уже есть незавершённый шаг. Оставлю его в плане."], [], state, emotion, theme);
        }
        if (!CompanionState.HasValidProtocolState(protocol, step: 0, belief: null)
            || (protocol == CompanionProtocolContent.NextStep && (state.CheckedConclusion is null || state.OpenPlan is not null)))
        {
            return CompanionReply.Empty(state);
        }

        return AskProtocol(state with
        {
            Protocol = protocol,
            NewPlan = protocol == CompanionProtocolContent.Experiment ? null : state.NewPlan,
            ProtocolStep = 0,
            ProtocolNotes = [],
            ProtocolBelief = null,
            ProtocolOffered = true,
            TurnsSinceOffer = 0,
            LastQuestion = null,
            LastQuestionId = null,
            QuestionPending = false,
            OfferedPrimary = null,
            OfferedAlternative = null
        }, emotion, theme);
    }

    private CompanionReply AskProtocol(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (IsTraumaProtocol(state))
        {
            return AskTrauma(state, emotion, theme);
        }

        string question = state.Protocol switch
        {
            CompanionProtocolContent.Experiment => CompanionProtocolContent.ExperimentQuestion(state.ProtocolStep, english),
            CompanionProtocolContent.Review => CompanionProtocolContent.ReviewQuestion(state.Prediction ?? string.Empty, state.ProtocolStep, english),
            CompanionProtocolContent.Think => CompanionProtocolContent.ThinkQuestion(state.ProtocolStep, state.ProtocolNotes, english),
            CompanionProtocolContent.Deeper => CompanionProtocolContent.DeeperQuestion(state.ProtocolStep, english),
            CompanionProtocolContent.NextStep => english
                ? "What small step would you like to try based on your conclusion? I'll save it for our next chat."
                : "Какой маленький шаг хочется попробовать с учётом вашего вывода? Я сохраню его до следующего разговора.",
            _ => CompanionProtocolContent.SolveQuestion(state.ProtocolStep, english)
        };
        IReadOnlyList<ChatQuickReply> chips = IsProtocolScale(state)
            ? [.. RatingReplies(), CompanionProtocolContent.StopChip(english)]
            : [CompanionProtocolContent.StopChip(english)];
        return Reply([question], chips, state, emotion, theme);
    }

    private static bool IsBeliefStep(int step) => step is CompanionProtocolContent.ThinkBeliefBefore or CompanionProtocolContent.ThinkBeliefAfter;

    private static bool IsProtocolScale(CompanionState state) => state.Protocol switch
    {
        CompanionProtocolContent.Think => IsBeliefStep(state.ProtocolStep),
        CompanionProtocolContent.Experiment or CompanionProtocolContent.Review => state.ProtocolStep == 1,
        _ => false
    };

    private CompanionReply StopProtocol(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme) =>
        Reply([CompanionProtocolContent.Stopped(english)], [], EndProtocol(state), emotion, theme);

    private static CompanionState EndProtocol(CompanionState state) =>
        state with
        {
            Protocol = null,
            ProtocolStep = 0,
            ProtocolNotes = [],
            ProtocolBelief = null,
            TurnsSinceOffer = 0,
            LastQuestion = null,
            LastQuestionId = null,
            QuestionPending = false,
            OfferedPrimary = null,
            OfferedAlternative = null
        };

    /// <summary>The next answer of an exercise: typed words, or a 0..10 rating (typed or tapped) on a belief step.</summary>
    private CompanionReply ContinueProtocol(CompanionState state, string? text, int? rating)
    {
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        CompanionTheme? theme = ParseTheme(state.Theme);
        string? words = text?.Trim();
        if (words is { Length: > 0 } && IsProtocolStopRequest(words))
        {
            return StopProtocol(state, emotion, theme);
        }

        if (IsTraumaProtocol(state))
        {
            return ContinueTrauma(state, words, rating, emotion, theme);
        }

        if (IsProtocolScale(state))
        {
            if (rating is not { } belief && !(words is not null && TryParseRating(words, out belief)))
            {
                return AskProtocol(state, emotion, theme);
            }

            if (state.Protocol == CompanionProtocolContent.Review)
            {
                return FinishExperiment(state, belief, emotion, theme);
            }
            if (state.ProtocolStep == CompanionProtocolContent.ThinkBeliefBefore)
            {
                if (state.Protocol == CompanionProtocolContent.Think && belief == 0)
                {
                    return Reply([english ? "That thought already feels unconvincing. We can stop here."
                        : "Эта мысль уже не кажется убедительной. Можно остановиться здесь."],
                        [], EndProtocol(state) with { CheckedConclusion = null }, emotion, theme);
                }
                return AskProtocol(state with { ProtocolBelief = belief, ProtocolStep = state.ProtocolStep + 1 }, emotion, theme);
            }

            return FinishThink(state, belief, emotion, theme);
        }

        if (string.IsNullOrWhiteSpace(words))
        {
            return AskProtocol(state, emotion, theme);
        }

        if (state.Protocol is CompanionProtocolContent.Experiment or CompanionProtocolContent.Review && words.Length > MaxProtocolNote)
        {
            string shorter = english ? "Could you put that in one brief sentence?"
                : "Можете передать суть одним коротким предложением?";
            return Reply([shorter], [CompanionProtocolContent.StopChip(english)], state, emotion, theme);
        }

        if (state is { Protocol: CompanionProtocolContent.Experiment, ProtocolStep: 2 })
        {
            if (state.HasPendingStep || state.ProtocolNotes is not [var prediction] || string.IsNullOrWhiteSpace(prediction))
            {
                return StopProtocol(state, emotion, theme);
            }
            if (words.Length > CompanionProtocolContent.MaxPlanLength)
            {
                string shorter = english ? "Could you shorten the step to one brief sentence?"
                    : "Можете сократить шаг до одного короткого предложения?";
                return Reply([shorter], [CompanionProtocolContent.StopChip(english)], state, emotion, theme);
            }
            string action = words;
            string note = english ? $"Saved your step “{action}”. We can check the prediction later."
                : $"Шаг сохранён — «{action}». Позже сверим результат с прогнозом.";
            return Reply([note], [], EndProtocol(state) with
            {
                Turns = state.Turns + 1, NewPlan = action, Prediction = prediction, PredictionRating = state.ProtocolBelief
            }, emotion, theme);
        }

        if (state.Protocol == CompanionProtocolContent.NextStep)
        {
            string plan = ClipPlan(words);
            string message = english ? $"Your next step — “{plan}”." : $"Ваш следующий шаг — «{plan}».";
            return Reply([message], [], EndProtocol(state) with { Turns = state.Turns + 1, NewPlan = plan }, emotion, theme);
        }

        CompanionState answered = state with
        {
            Turns = state.Turns + 1,
            ProtocolNotes = [.. state.ProtocolNotes, words.Length > MaxProtocolNote ? words[..MaxProtocolNote] : words],
            ProtocolStep = state.ProtocolStep + 1
        };

        return answered.Protocol switch
        {
            CompanionProtocolContent.Deeper when answered.ProtocolStep >= CompanionProtocolContent.DeeperSteps => FinishDeeper(answered, emotion, theme),
            CompanionProtocolContent.Solve when answered.ProtocolStep >= CompanionProtocolContent.SolveSteps => FinishSolve(answered, emotion, theme),
            _ => AskProtocol(answered, emotion, theme)
        };
    }

    private CompanionReply FinishExperiment(CompanionState state, int after, CompanionEmotion emotion, CompanionTheme? theme)
    {
        if (state.Prediction is not { } prediction || state.PredictionRating is not (>= 0 and <= 10)
            || state.ProtocolNotes is not [var action, var observation])
        {
            return StopProtocol(state, emotion, theme);
        }

        string summary = english
            ? $"Prediction — “{prediction}”\nStep — “{action}”\nObserved — “{observation}”\nConfidence — {state.PredictionRating}/10 → {after}/10"
            : $"Прогноз — «{prediction}»\nШаг — «{action}»\nНа деле — «{observation}»\nУверенность — {state.PredictionRating}/10 → {after}/10";
        return Reply([summary], [new(ChatQuickReplyKinds.Act, english ? "Remember for other chats" : "Запомнить для других чатов", "experiment:save")],
            EndProtocol(state) with { ExperimentSummary = summary, Prediction = null, PredictionRating = null }, emotion, theme);
    }

    private CompanionReply FinishThink(CompanionState state, int after, CompanionEmotion emotion, CompanionTheme? theme)
    {
        // Notes: the thought, facts for, facts against, what one would tell a friend, the fairer wording.
        IReadOnlyList<string> notes = state.ProtocolNotes;
        int before = state.ProtocolBelief ?? after;
        string summary = CompanionProtocolContent.ThinkSummary(notes, before, after, english);
        List<ChatQuickReply> chips = [];
        if (after > before)
        {
            return Reply([summary, english ? "The thought feels stronger now. Let's pause here."
                : "Мысль стала убедительнее. Давайте сделаем паузу."], [],
                EndProtocol(state) with { CheckedConclusion = notes.ElementAtOrDefault(4) }, emotion, theme);
        }
        if (after == before && !state.PracticesDeclined && state.LastUnhelpfulPractice != nameof(TechniqueId.ThoughtRecord))
        {
            chips.Add(PracticeReply(nameof(TechniqueId.ThoughtRecord), CompanionContent.StartLabel(TechniqueId.ThoughtRecord, english)));
        }
        else if (after < before && !state.HasPendingStep && state.OpenPlan is null && state.NewPlan is null)
        {
            chips.Add(new ChatQuickReply(ChatQuickReplyKinds.Act, english ? "Plan a step" : "Наметить шаг",
                "protocol:" + CompanionProtocolContent.NextStep));
        }
        if (!state.HasPendingStep && state.OpenPlan is null)
        {
            chips.Add(new(ChatQuickReplyKinds.Act, english ? "Test a prediction" : "Проверить прогноз", "protocol:experiment"));
        }
        chips.Add(new ChatQuickReply(ChatQuickReplyKinds.More, CompanionContent.MoreLabel(english)));
        return Reply([summary], chips, EndProtocol(state) with { CheckedConclusion = notes.ElementAtOrDefault(4) }, emotion, theme);
    }

    private CompanionReply FinishDeeper(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme)
    {
        // Notes: the thought, what would be hardest, what it says about oneself, what one would tell a friend, the kinder wording.
        IReadOnlyList<string> notes = state.ProtocolNotes;
        string summary = CompanionProtocolContent.DeeperSummary(
            notes.ElementAtOrDefault(0) ?? string.Empty, notes.ElementAtOrDefault(2) ?? string.Empty, notes.ElementAtOrDefault(4) ?? string.Empty, english);
        return Reply(
            [summary],
            [
                PracticeReply(nameof(TechniqueId.SelfCompassion), CompanionContent.StartLabel(TechniqueId.SelfCompassion, english)),
                new ChatQuickReply(ChatQuickReplyKinds.More, CompanionContent.MoreLabel(english))
            ],
            EndProtocol(state),
            emotion,
            theme);
    }

    private CompanionReply FinishSolve(CompanionState state, CompanionEmotion emotion, CompanionTheme? theme)
    {
        // Notes: the task, the options, the chosen one, the first step and when.
        IReadOnlyList<string> notes = state.ProtocolNotes;
        string step = notes.ElementAtOrDefault(3) ?? string.Empty;
        string summary = CompanionProtocolContent.SolveSummary(notes.ElementAtOrDefault(0) ?? string.Empty, notes.ElementAtOrDefault(2) ?? string.Empty, step, english);
        return Reply(
            [summary],
            [new ChatQuickReply(ChatQuickReplyKinds.More, CompanionContent.MoreLabel(english))],
            EndProtocol(state) with { NewPlan = ClipPlan(step) },
            emotion,
            theme);
    }

    private static string ClipPlan(string text)
    {
        string trimmed = text.Trim();
        return trimmed.Length <= CompanionProtocolContent.MaxPlanLength ? trimmed : trimmed[..CompanionProtocolContent.MaxPlanLength].TrimEnd() + "…";
    }

    private CompanionReply AnswerPlan(CompanionState state, string result, CompanionEmotion emotion, CompanionTheme? theme)
    {
        CompanionState resolved = state with { OpenPlan = null, OpenPlanAt = null, PlanEpisodeTurn = null, PlanResolved = true };
        if (state.OpenPlan is { } action && state.Prediction is not null && state.PredictionRating is not null
            && result is "done" or "partly")
        {
            return AskProtocol(resolved with { Protocol = CompanionProtocolContent.Review, ProtocolStep = 0,
                ProtocolNotes = [action], ProtocolBelief = null, LastQuestionId = null }, emotion, theme);
        }
        return Reply([CompanionProtocolContent.PlanAnswer(result, english)], [],
            resolved with { LastQuestionId = PlanResultQuestionId, Prediction = null, PredictionRating = null }, emotion, theme);
    }
}
