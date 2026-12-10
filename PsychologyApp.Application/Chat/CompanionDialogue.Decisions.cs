using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;

namespace PsychologyApp.Application.Chat;

public sealed partial class CompanionDialogue
{
    private CompanionReply? RespondToDecisionOrContextualWhy(CompanionState previous, string text, SituationAnalysis analysis)
    {
        CompanionEmotion priorEmotion = ParseEmotion(previous.Emotion);
        if (analysis is { HasLoss: true } or { MentionsTrauma: true } or { IsFlashback: true }
            or { EmotionAttributedToOther: true } or { Emotion: CompanionEmotion.Panic }
            or { IsIntense: true, HasBodySymptoms: true }
            || previous.GriefShared || priorEmotion == CompanionEmotion.Panic
            || CompanionCaseContent.ParseGoal(text, asked: false) == CompanionCaseContent.GoalVent)
        {
            return null;
        }

        CompanionDecision? decision = null;
        if (CompanionDecisionContent.ReadChoice(text) is { } choice)
        {
            decision = new(choice, previous.Turns + 1);
            decision = CompanionDecisionContent.ApplyConstraints(decision, text) ?? decision;
        }
        else if (previous.Decision is { } ongoing
            && previous.Turns - ongoing.Turn <= 4
            && CompanionDecisionContent.ApplyConstraints(ongoing, text, requireOnlyConstraints: true) is { } revised)
        {
            decision = revised;
            // A standalone deadline or availability update supplies a fact about the choice.
            analysis = SituationAnalysis.Empty;
        }

        CompanionUserDecision? userDecision = null;
        bool ambiguousOption = false;
        bool unavailableOption = false;
        if (decision is null && CompanionUserDecision.ReadChoice(text) is { } declared)
        {
            userDecision = declared.AddInitialContext(text);
        }
        else if (decision is null && previous.UserDecision is { } current
            && (analysis.Event == CompanionEvent.None || previous.Event is null
                || analysis.Event == CompanionCaseContent.ParseEvent(previous.Event))
            && !DeniesCurrentEvent(previous, analysis))
        {
            userDecision = current.ReadUpdate(text, out ambiguousOption, out unavailableOption);
            if (userDecision is not null || ambiguousOption)
            {
                analysis = SituationAnalysis.Empty;
            }
        }

        string? whyDisclosure = null;
        if (decision is null && userDecision is null && !ambiguousOption)
        {
            if (CompanionDecisionContent.AsksAboutAfterConversation(text))
            {
                whyDisclosure = text;
            }
            else if (previous.RecentTexts.LastOrDefault() is { } lastDisclosure
                && CompanionDecisionContent.IsConversationFollowUp(text, lastDisclosure))
            {
                whyDisclosure = lastDisclosure;
            }
        }

        string reply;
        if (decision is not null)
        {
            reply = CompanionDecisionContent.Compare(decision, english);
        }
        else if (userDecision is not null)
        {
            reply = unavailableOption
                ? (english ? "You marked this option as unavailable. " : "Вы отметили этот вариант как недоступный. ")
                    + userDecision.Describe(english, includeSelection: false)
                : userDecision.Describe(english);
        }
        else if (ambiguousOption)
        {
            reply = english ? "Which option do you mean? You can name it in a few words."
                : "Какой вариант вы имеете в виду? Можно назвать его в двух словах.";
        }
        else if (whyDisclosure is not null)
        {
            reply = CompanionDecisionContent.WhyAfterConversation(whyDisclosure, english);
        }
        else
        {
            return null;
        }

        CompanionState updated = UpdateCurrentContext(previous, analysis) with
        {
            Turns = previous.Turns + 1,
            LastQuestionId = null,
            OfferedPrimary = null,
            OfferedAlternative = null,
            AwaitingPostPracticeRating = false
        };
        CompanionEmotion emotion = ParseEmotion(updated.Emotion);
        updated = RememberMeaningfulContext(updated, previous, text, analysis, emotion);
        if (decision is not null)
        {
            updated = updated.WithUserDecision(null) with
            {
                Decision = decision with { Turn = updated.Turns },
                Goal = CompanionCaseContent.GoalUnderstand,
                GoalAsked = true
            };
        }
        else if (userDecision is not null)
        {
            updated = updated.WithUserDecision(userDecision) with
            {
                Decision = null,
                Goal = CompanionCaseContent.GoalUnderstand,
                GoalAsked = true
            };
        }

        return Reply([reply], [], updated, emotion, ParseTheme(updated.Theme));
    }
}
