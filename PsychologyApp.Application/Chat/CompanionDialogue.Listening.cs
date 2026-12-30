using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

public sealed partial class CompanionDialogue
{
    private CompanionReply ListeningReply(CompanionState state, string line) =>
        Reply([line], [], state with
        {
            Turns = state.Turns + 1, LastQuestionId = null, LastQuestion = null,
            OfferedPrimary = null, OfferedAlternative = null, AwaitingPostPracticeRating = false,
            PracticeBaseline = null, LastIntensityAtUtc = null
        }, ParseEmotion(state.Emotion), ParseTheme(state.Theme));

    private CompanionReply DropEvent(CompanionState state) =>
        Reply([english ? "I won't ask about it again." : "Больше не буду об этом спрашивать."], [],
            CloseStalePlanQuestion(state) with { PlanResolved = true }, ParseEmotion(state.Emotion), ParseTheme(state.Theme));

    private CompanionReply? RespondToListeningRequest(CompanionState state, string text)
    {
        if (text.Length > 512 || UtteranceText.WithoutQuotedSpeech(text) != text)
        {
            return null;
        }

        string request = UtteranceText.Normalize(text);
        if (request is "без вопросов пока" or "пока без вопросов" or "не задавай пока вопросов" or "не задавай вопросов"
            or "просто послушай без вопросов" or "no questions for now" or "please stop asking questions" or "no questions please")
        {
            return ListeningReply(EndProtocol(state) with { PauseQuestions = true },
                english ? "I'm listening. I'll hold off on questions." : "Я слушаю. Пока без вопросов.");
        }
        if (request is "можно спрашивать" or "можно снова задавать вопросы" or "можешь задавать вопросы"
            or "you can ask questions again" or "questions are fine now")
        {
            return ListeningReply(state with { PauseQuestions = false },
                english ? "What would you like to explore?" : "Что хочется разобрать подробнее?");
        }
        if (request is "отвечай короче" or "давай покороче" or "говори короче" or "keep it short" or "shorter replies please"
            or "отвечай подробнее" or "можно подробнее дальше" or "longer replies please")
        {
            bool brief = request is not ("отвечай подробнее" or "можно подробнее дальше" or "longer replies please");
            return ListeningReply(state with { BriefReplies = brief }, brief
                ? english ? "I'll keep it short." : "Буду короче."
                : english ? "I'll give more detail." : "Буду отвечать подробнее.");
        }

        if (request is "я уже отвечал" or "я уже отвечала" or "ты уже спрашивал" or "ты уже спрашивала"
            or "я уже говорил" or "я уже говорила" or "i already answered" or "you already asked"
            or "я уже отвечал на этот вопрос" or "я уже отвечала на этот вопрос" or "ive already answered that"
            || (state.QuestionPending && WordCount(request) <= 8
                && ContainsMarker(request, "опять тот же вопрос", "снова тот же вопрос", "the same question again",
                    "ты снова спрашиваешь", "you keep asking")))
        {
            return ListeningReply(EndProtocol(state),
                english ? "Sorry for repeating myself. You don't need to answer again."
                    : "Извините за повтор. Отвечать заново не нужно.");
        }

        if (request is "это вообще не про меня" or "ты совсем не понял" or "thats not me at all" or "you got me completely wrong")
        {
            return ListeningReply(StartNewTopic(state),
                english ? "I got that wrong. I'll set that interpretation aside." : "Я ошибся. Отложим эту версию.");
        }

        string? correction = AfterPrefix(text, "ты не понял. речь про ", "ты не поняла. речь про ", "вы не поняли. речь про ",
            "ты не понял, я про ", "ты не понял. я про ", "you misunderstood. i mean ", "you misunderstood, i mean ",
            "you got it wrong. i mean ");
        if (correction is not null)
        {
            CompanionState fresh = StartNewTopic(state);
            SituationAnalysis analysis = analyzer.Analyze(correction);
            if (NeedsSpecialCare(analysis))
            {
                return RespondToStatement(fresh, correction, analysis);
            }
            CompanionState corrected = RememberMeaningfulContext(fresh, fresh, correction, analysis, analysis.Emotion);
            return ListeningReply(corrected, english ? $"Thanks for correcting me. Let's focus on “{correction}”."
                : $"Спасибо за поправку. Вернёмся к теме «{correction}».");
        }

        if (state.Protocol is not null)
        {
            return null;
        }

        string? subject = AfterPrefix(text, "спроси потом, как пройдет ", "спроси потом, как пройдёт ",
            "спроси потом как пройдет ", "спроси потом как пройдёт ", "потом спроси про ", "спроси потом про ",
            "ask me later about ", "ask me later how ", "check back about ");
        if (subject is not null && subject.Any(char.IsLetterOrDigit))
        {
            if (state.OpenPlan is not null || state.HasPendingStep)
            {
                return ListeningReply(state, english ? "There's already a follow-up. I've kept the earlier one."
                    : "У нас уже есть тема для возвращения. Оставлю её.");
            }
            if (subject.EndsWith(" goes", StringComparison.OrdinalIgnoreCase))
            {
                subject = subject[..^5].TrimEnd();
            }
            if (subject.Length > CompanionProtocolContent.MaxPlanLength)
            {
                return ListeningReply(state, english ? "Please name the event in a few words." : "Назовите событие в нескольких словах.");
            }
            return ListeningReply(state with { NewPlan = subject, NewEventCheckIn = true, PlanResolved = false },
                english ? $"I can check back about “{subject}” in a new chat. No notification."
                    : $"Смогу спросить про «{subject}» в новом чате. Уведомления не будет.");
        }
        return null;
    }

    private static string? AfterPrefix(string text, params ReadOnlySpan<string> prefixes)
    {
        foreach (string prefix in prefixes)
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string rest = text[prefix.Length..].Trim().TrimEnd('.', '!', '…').TrimEnd();
                return rest.Length > 0 ? rest : null;
            }
        }
        return null;
    }

    private static bool NeedsSpecialCare(SituationAnalysis analysis) =>
        analysis.HasLoss || analysis.MentionsTrauma || analysis.IsFlashback || analysis.HasBodySymptoms
        || analysis.EmotionAttributedToOther || analysis.Emotion == CompanionEmotion.Panic;

    private CompanionReply? RespondToReflection(CompanionState previous, string text, string words, SituationAnalysis analysis)
    {
        if (previous.PauseQuestions || previous.GriefShared || previous.AwaitingPostPracticeRating
            || previous.Goal == CompanionCaseContent.GoalVent || NeedsSpecialCare(analysis)
            || text.Contains('?') || UtteranceText.WithoutQuotedSpeech(text) != text)
        {
            return null;
        }

        bool exploring = previous.LastQuestionId?.StartsWith("explore-", StringComparison.Ordinal) == true;
        bool explicitExploration = words.StartsWith("хочу разобраться ", StringComparison.Ordinal)
            || words.StartsWith("i want to understand ", StringComparison.Ordinal);
        bool mixed = words.StartsWith("но ", StringComparison.Ordinal) || words.StartsWith("but ", StringComparison.Ordinal)
            || words.StartsWith("боюсь ", StringComparison.Ordinal) || words.StartsWith("я боюсь ", StringComparison.Ordinal)
            || words.StartsWith("im afraid ", StringComparison.Ordinal) || words.StartsWith("i am afraid ", StringComparison.Ordinal)
            || words.Contains(" но ", StringComparison.Ordinal) || words.Contains(" but ", StringComparison.Ordinal);
        bool outburst = ContainsMarker(words, "сорвался", "сорвалась", "накричал", "накричала", "наорал", "наорала",
            "lost my temper", "yelled", "shouted", "snapped");
        if (!mixed && !exploring && !explicitExploration && previous.LastQuestionId != "mixed-goals" && !outburst)
        {
            return null;
        }
        CompanionState current = UpdateCurrentContext(previous, analysis);
        CompanionState state = RememberMeaningfulContext(current, previous, text, analysis, ParseEmotion(current.Emotion)) with
        {
            Turns = previous.Turns + 1, OfferedPrimary = null, OfferedAlternative = null, LastQuestionId = null
        };
        CompanionEmotion emotion = ParseEmotion(state.Emotion);
        CompanionTheme? theme = ParseTheme(state.Theme);
        if (previous.LastQuestionId == "mixed-goals" && words is "нет" or "нет это не так" or "no" or "thats not it")
        {
            return ListeningReply(StartNewTopic(previous), english ? "I got that wrong. How would you put it?"
                : "Я ошибся. Как бы вы сами это описали?");
        }
        if (previous.LastQuestionId == "mixed-goals" && words is "да" or "точно" or "yes" or "exactly")
        {
            return ListeningReply(previous, english ? "What would you want to protect while making that change?"
                : "Что вам важно сохранить, если решитесь на перемены?");
        }

        if (outburst && previous.Goal is null && !previous.GoalAsked && !words.Contains("совет", StringComparison.Ordinal)
            && !words.Contains("advice", StringComparison.Ordinal)
            && ContainsMarker(words, "я ужасный", "я ужасная", "я плохой отец", "я плохая мать", "я все порчу",
                "im a terrible", "i am a terrible", "im a bad parent", "i ruin everything")
            && CompanionCaseContent.ParseGoal(text, asked: false) is null)
        {
            return Reply([english ? "You're judging yourself harshly. Would it help to talk or look at what led up to it?"
                : "Вы строго себя судите. Хочется выговориться или понять, что привело к срыву?"],
                CompanionCaseContent.GoalChips(english), state with { GoalAsked = true, LastQuestionId = CompanionCaseContent.GoalQuestionId },
                emotion, theme);
        }

        if (mixed && text.Length <= 240 && !previous.AskedQuestions.Contains("mixed-goals"))
        {
            string[] parts = text.Split([", но ", ", but ", ". Но ", ". But "], 2, StringSplitOptions.TrimEntries);
            string? desire = parts.Length == 2 ? parts[0] : previous.RecentTexts.LastOrDefault();
            string concern = parts.Length == 2 ? parts[1] : AfterPrefix(text, "но ", "but ") ?? text;
            if (desire is { Length: <= 160 } && !desire.Contains('?')
                && UtteranceText.WithoutQuotedSpeech(desire) == desire
                && !UtteranceClassifier.IsExplicitAdviceRequest(desire)
                && CompanionCaseContent.ParseGoal(desire, asked: false) is null
                && AfterPrefix(desire, "я хочу ", "мне хочется ", "i want to ", "i'd like to ") is not null
                && AfterPrefix(concern, "боюсь ", "я боюсь ", "страшно ", "i'm afraid ", "i am afraid ", "i worry ", "i'm scared ") is not null)
            {
                desire = desire.TrimEnd('.', '!');
                concern = concern.TrimEnd('.', '!');
                string line = english ? $"You said “{desire}” and “{concern}”. Are those pulling you in different directions?"
                    : $"Вы говорите «{desire}» и «{concern}». Правильно понимаю, что это две стороны одного выбора?";
                return Reply([line], [], state.WithAsked("mixed-goals") with { LastQuestionId = "mixed-goals" }, emotion, theme);
            }
        }

        if (!(exploring || explicitExploration)
            || UtteranceClassifier.Classify(text, analysis.Emotion != CompanionEmotion.Unknown) is not Utterance.Statement)
        {
            return null;
        }

        state = state with { Goal = CompanionCaseContent.GoalUnderstand, GoalAsked = true };
        (string Id, string Question)? next = null;
        foreach ((string id, bool known, string question) in new (string, bool, string)[]
        {
            ("explore-thought", ContainsMarker(words, "подумал", "подумала", "мне показалось", "i thought", "it seemed"),
                english ? "What went through your mind then?" : "Какая мысль тогда возникла?"),
            ("explore-feeling", analysis.Emotion != CompanionEmotion.Unknown || ContainsMarker(words, "мне страшно", "i feel"),
                english ? "What did you feel then?" : "Что вы тогда почувствовали?"),
            ("explore-need", ContainsMarker(words, "мне нужно", "мне хотелось", "мне важно", "i needed", "i wanted"),
                english ? "What did you need most in that moment?" : "Что вам было нужнее всего в тот момент?"),
            ("explore-reaction", ContainsMarker(words, "я ответил", "я ответила", "я ушел", "я ушла", "i left", "i replied"),
                english ? "How did you respond?" : "Как вы отреагировали?"),
            ("explore-result", ContainsMarker(words, "в итоге", "после этого", "as a result", "after that"),
                english ? "What changed afterward?" : "Что изменилось после этого?")
        })
        {
            if (known && !state.AskedQuestions.Contains(id))
            {
                state = state.WithAsked(id);
            }
            if (!state.AskedQuestions.Contains(id))
            {
                next ??= (id, question);
            }
        }
        if (next is { } step)
        {
            return Reply([step.Question], [], state.WithAsked(step.Id) with { LastQuestionId = step.Id }, emotion, theme);
        }
        return Reply([english ? "We can pause here. Take a moment to notice what stands out."
            : "Здесь можно остановиться и отметить для себя, что стало яснее."], [], state, emotion, theme);
    }

    private static bool ContainsMarker(string words, params ReadOnlySpan<string> markers)
    {
        foreach (string marker in markers)
        {
            int position = words.IndexOf(marker, StringComparison.Ordinal);
            if (position >= 0 && (position == 0 || words[position - 1] == ' ')
                && (position + marker.Length == words.Length || words[position + marker.Length] == ' '))
            {
                return true;
            }
        }
        return false;
    }

    private CompanionReply ListenWithoutPrompt(CompanionState state, string text, CompanionEmotion emotion, CompanionTheme? theme)
    {
        string line = emotion != CompanionEmotion.Unknown && !state.BriefReplies && !text.Contains('?')
            ? CompanionSmallTalk.Validation(emotion, english, _random)
            : CompanionDialogueContent.Acknowledgement(english, _random);
        return Reply([line], [], state with { OfferedPrimary = null, OfferedAlternative = null, LastQuestionId = null }, emotion, theme);
    }

    private CompanionReply ReviewReply(CompanionReply reply, CompanionState before, CompanionInput input)
    {
        if (input is not CompanionInput.FreeText free || reply.Action is not null || reply.State.Protocol is not null
            || before.Protocol is not null || reply.Messages.Count == 0 || reply.State.ProfessionalHelpNoted != before.ProfessionalHelpNoted
            || reply.State.GriefShared || reply.State.TraumaAcknowledged || reply.Emotion == CompanionEmotion.Panic
            || reply.State.UserDecision is not null || reply.State.Decision is not null || reply.State.ActiveEpisode is not null)
        {
            return reply;
        }

        if (reply.State.BriefReplies && reply.Messages.Count > 1 && reply.State.QuestionPending && reply.QuickReplies.Count == 0)
        {
            reply = reply with { Messages = [reply.Messages[^1]] };
        }
        if (reply.State.QuestionPending && reply.QuickReplies.Count == 0 && reply.State.LastQuestionId is null
            && before.RecentReplies.Contains(reply.Messages[^1], StringComparer.Ordinal)
            && !UtteranceClassifier.IsRephraseRequest(free.Value)
            && UtteranceClassifier.Classify(free.Value, false) != Utterance.AsksToRepeat)
        {
            return reply with
            {
                Messages = reply.Messages.Count > 1 ? reply.Messages.Take(reply.Messages.Count - 1).ToArray()
                    : [english ? "I'm listening." : "Я слушаю."],
                State = reply.State with { QuestionPending = false, LastQuestion = null }
            };
        }
        return reply;
    }
}
