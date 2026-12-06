using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

public sealed partial class CompanionDialogue
{
    private const string EpisodeQuestionId = "which-episode";
    private const string EpisodeDetailsQuestionId = "which-episode-details";

    private static bool IsExplicitPlanCompletion(string text, string plan)
    {
        string normalized = UtteranceText.Normalize(text);
        if (normalized is "я уже это сделал" or "я уже это сделала" or "уже сделал" or "уже сделала"
            or "i already did it" or "i already did that" or "already done")
        {
            return true;
        }

        string step = UtteranceText.Normalize(plan);
        return (normalized is "я все таки с ним поговорил" or "я все таки с ним поговорила"
                or "я все таки с ней поговорил" or "я все таки с ней поговорила"
                or "i finally talked to him" or "i finally talked to her")
            && (step.Contains("поговор", StringComparison.Ordinal) || step.Contains("talk", StringComparison.Ordinal));
    }

    private CompanionState BindDatedEpisode(CompanionState state, string text, SituationAnalysis analysis, DateOnly today)
    {
        if (analysis is { HasLoss: true } or { MentionsTrauma: true } or { IsFlashback: true }
            or { EmotionAttributedToOther: true } || analysis.Event == CompanionEvent.None
            || analysis.Persons is not [var person] || CompanionEpisodeDate.ReadMention(text, today) is not { } date)
        {
            return state;
        }

        string? theme = analysis.Themes.Count > 0 ? analysis.Themes[0].ToString() : null;
        string personName = person.ToString();
        string eventName = analysis.Event.ToString();
        CompanionContextNote[] matches = state.ContextNotes.Where(note => note.EpisodeDate == date
            && note.Event == eventName && note.Person == personName
            && (note.Theme is null || theme is null || note.Theme == theme)).Take(2).ToArray();
        if (matches.Length > 1)
        {
            return state.ActiveEpisodeTurn is null ? state : StartNewTopic(state);
        }

        if (matches is [var match])
        {
            return match.EpisodeTurn == state.ActiveEpisodeTurn ? state : ResumeEpisode(state, match);
        }

        if (state.Event is not null || state.ActiveEpisodeTurn is not null)
        {
            state = StartNewTopic(state);
        }

        return state.RememberDatedEpisode(text, theme, personName, eventName, date);
    }

    private static CompanionState ResumeEpisode(CompanionState state, CompanionContextNote note) =>
        StartNewTopic(state) with
        {
            ActiveEpisodeTurn = note.EpisodeTurn,
            Person = note.Person,
            Theme = note.Theme,
            Event = note.Event,
            Goal = note.Goal ?? state.Goal,
            GoalAsked = note.Goal is not null || state.GoalAsked,
            AskedQuestions = note.AskedQuestions ?? [],
            LastLaunchedPractice = note.LastPractice,
            LastUnhelpfulPractice = note.LastUnhelpfulPractice
        };

    private CompanionReply? RespondToEpisodeReference(CompanionState state, string text, SituationAnalysis analysis, DateOnly today)
    {
        if (analysis is { HasLoss: true } or { MentionsTrauma: true } or { IsFlashback: true })
        {
            return null;
        }

        if (state.ActiveEpisode is { EpisodeDate: { } date } active
            && !HasUserContext(analysis)
            && CompanionEpisodeDate.ReadCorrection(text, today, date) is { } corrected && corrected != date)
        {
            // Replace the outdated excerpt in recall, while leaving the chat transcript intact.
            string excerpt = text.Trim();
            CompanionState updated = state.WithText(text) with
            {
                FirstQuote = null,
                LastQuestionId = null,
                ContextNotes = state.ContextNotes.Select(note => note == active
                    ? note with { EpisodeDate = corrected, Text = excerpt[..Math.Min(excerpt.Length, 110)] }
                    : note).ToArray()
            };
            string reply = english ? "I’ve updated when that happened. What would help with it now?"
                : "Я учту, когда это произошло. Что сейчас могло бы помочь в этой ситуации?";
            return Reply([reply], [], updated, ParseEmotion(updated.Emotion), ParseTheme(updated.Theme));
        }

        if (!state.QuestionPending || state.LastQuestionId is not (EpisodeQuestionId or EpisodeDetailsQuestionId))
        {
            return null;
        }

        DateOnly? requestedDate = CompanionEpisodeDate.ReadReference(text, today);
        string? namedPerson = analysis is { Emotion: CompanionEmotion.Unknown, Event: CompanionEvent.None, Persons: [var person] }
            && WordCount(text) <= 5 && UtteranceClassifier.Classify(text, hasFeeling: false) == Utterance.Statement
                ? person.ToString() : null;
        if (requestedDate is null && namedPerson is null)
        {
            return null;
        }

        CompanionContextNote[] candidates = state.ContextNotes
            .Where(note => state.PendingEpisodeTurns.Contains(note.Turn)
                && (requestedDate is null || note.EpisodeDate == requestedDate)
                && (namedPerson is null || note.Person == namedPerson))
            .Take(2).ToArray();
        if (candidates is not [var selected])
        {
            string question = english ? "Who was involved, or what happened that day?" : "Кто был там или что произошло в тот день?";
            return Reply([question], [], state.WithText(text) with { LastQuestionId = EpisodeDetailsQuestionId },
                ParseEmotion(state.Emotion), ParseTheme(state.Theme));
        }

        CompanionState resumed = ResumeEpisode(state, selected).WithText(text) with { LastRecalledContextTurn = selected.Turn };
        if (selected.PendingQuestion is { } questionId && CompanionCaseContent.EventQuestion(questionId, english) is { } pending)
        {
            return Reply([pending], [], resumed with { LastQuestionId = questionId },
                ParseEmotion(resumed.Emotion), ParseTheme(resumed.Theme));
        }

        string continuation = english ? "What has changed since then?" : "Что изменилось с тех пор?";
        return Reply([continuation], [], resumed, ParseEmotion(resumed.Emotion), ParseTheme(resumed.Theme));
    }
}
