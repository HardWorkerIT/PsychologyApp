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
        else if (previous.Decision is { } ongoing && ongoing.Turn == previous.Turns
            && CompanionDecisionContent.ApplyConstraints(ongoing, text, requireOnlyConstraints: true) is { } revised)
        {
            decision = revised;
            // A standalone deadline or availability update supplies a fact about the choice.
            analysis = SituationAnalysis.Empty;
        }

        string? whyDisclosure = null;
        if (decision is null)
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
            updated = updated with
            {
                Decision = decision with { Turn = updated.Turns },
                Goal = CompanionCaseContent.GoalUnderstand,
                GoalAsked = true
            };
        }

        return Reply([reply], [], updated, emotion, ParseTheme(updated.Theme));
    }
}
