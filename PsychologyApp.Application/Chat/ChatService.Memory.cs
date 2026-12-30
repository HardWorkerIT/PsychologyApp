using System.Globalization;
using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Conversation.Companion;
using PsychologyApp.Application.DataBackup;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;

namespace PsychologyApp.Application.Chat;

/// <summary>
/// The cross-chat memory of <see cref="ChatService"/>: what the companion carries between chats and the step
/// decided on in an earlier chat (the opening plan).
/// </summary>
public sealed partial class ChatService
{
    /// <summary>What the companion knows from earlier chats: the name and the practice that helped most. Memory wins over the chat's own copy, so a renamed person is renamed everywhere.</summary>
    private CompanionState WithMemory(CompanionState state, IReadOnlyDictionary<string, string> memory) =>
        state with
        {
            // The memory store is the authority for these cross-chat facts. Falling back to the session copy
            // resurrects a name or preference after the person explicitly forgets it.
            UserName = memory.TryGetValue(ChatMemoryKeys.Name, out string? name) && !string.IsNullOrWhiteSpace(name) ? name : null,
            PreferredPractice = ChatMemoryKeys.MostHelped(memory)?.ToString(),
            Reviews = PracticeReview.Read(memory.GetValueOrDefault(PracticeReview.Key), Now()),
            RememberedExperiment = memory.GetValueOrDefault(ChatMemoryKeys.Experiment),
            HasPendingStep = memory.ContainsKey(ChatMemoryKeys.Plan)
                && DateTime.TryParse(memory.GetValueOrDefault(ChatMemoryKeys.PlanAt), CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTime planned) && Now() - planned.ToUniversalTime() <= PlanForgetAfter,
            TraumaNotes = memory.TryGetValue(ChatMemoryKeys.TraumaNotes, out string? notes) ? notes : null
        };

    private static IReadOnlyDictionary<TechniqueId, int> PracticeTryCounts(IReadOnlyDictionary<string, string> memory) =>
        ChatMemoryKeys.CountsByTechnique(memory, ChatMemoryKeys.TriedPrefix);

    /// <summary>
    /// Only automatic check-ins wait six hours. Explicit requests still respect the two-week expiry.
    /// </summary>
    private static CompanionState WithOpeningPlan(CompanionState state, IReadOnlyDictionary<string, string> memory,
        DateTime now, bool requested = false)
    {
        if (!memory.TryGetValue(ChatMemoryKeys.Plan, out string? plan) || string.IsNullOrWhiteSpace(plan)
            || !memory.TryGetValue(ChatMemoryKeys.PlanAt, out string? at)
            || !DateTime.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime decided))
        {
            return state;
        }

        TimeSpan age = now - decided.ToUniversalTime();
        if (age < (requested ? TimeSpan.Zero : PlanAskAfter) || age > PlanForgetAfter)
        {
            return state;
        }

        state = state with
        {
            OpenPlan = plan, OpenPlanAt = at, PlanResolved = false, EventCheckIn = false,
            Prediction = null, PredictionRating = null
        };
        if (memory.GetValueOrDefault(ChatMemoryKeys.EventCheckIn) == "1")
        {
            return state with { EventCheckIn = true };
        }
        return memory.GetValueOrDefault(ChatMemoryKeys.Prediction) is { Length: > 0 and <= 300 } prediction
            && int.TryParse(memory.GetValueOrDefault(ChatMemoryKeys.PredictionRating), out int rating) && rating is >= 0 and <= 10
            ? state with { Prediction = prediction, PredictionRating = rating } : state;
    }

    private static readonly TimeSpan HeavyWindow = TimeSpan.FromDays(14);
    private const int HeavyTension = 7;

    private static readonly TimeSpan PlanAskAfter = TimeSpan.FromHours(6);
    private static readonly TimeSpan PlanForgetAfter = TimeSpan.FromDays(14);

    /// <summary>Carries what a turn revealed into the memory that outlives the chat: a new name, a started practice, a practice that helped,
    /// a step decided on (and that it was asked about), the topic of the chat.</summary>
    private List<ChatMemoryChange> MemoryChanges(CompanionState before, CompanionReply reply, IReadOnlyDictionary<string, string> memory, DateTime now, DateTime openedUtc)
    {
        List<ChatMemoryChange> changes = [];
        if (reply.State.ImmediateEffect is { } effect
            && Enum.TryParse(before.LastPractice ?? before.LastLaunchedPractice, out TechniqueId rated) && Enum.IsDefined(rated))
        {
            PracticeReview row = new(now.Ticks, rated, reply.Emotion, Math.Sign(effect), null);
            changes.Add(new(PracticeReview.Key, PracticeReview.Write(before.Reviews.Prepend(row))));
        }
        else if (reply.State.LaterEffect is { } later && before.Reviews.FirstOrDefault() is { } last && last.Due(now))
        {
            changes.Add(new(PracticeReview.Key, PracticeReview.Write(before.Reviews.Skip(1).Prepend(last with { Later = later }))));
        }
        string? recordedTopicKey = reply.State.TopicCounted is { } countedTopic && countedTopic != before.TopicCounted
            ? RecurringTopics.MemoryKey(countedTopic)
            : null;
        foreach ((string key, string value) in memory.Where(pair => pair.Key.StartsWith(RecurringTopics.MemoryPrefix, StringComparison.Ordinal)))
        {
            if (key == recordedTopicKey)
            {
                continue;
            }

            string? retained = RecurringTopics.RetainRecentDates(value, now);
            if (retained is null)
            {
                changes.Add(new ChatMemoryChange(key));
            }
            else if (!string.Equals(retained, value, StringComparison.Ordinal))
            {
                changes.Add(new ChatMemoryChange(key, retained));
            }
        }

        if (reply.State.TopicCounted is { } topic && topic != before.TopicCounted)
        {
            string key = RecurringTopics.MemoryKey(topic);
            changes.Add(new ChatMemoryChange(key, RecurringTopics.Record(RecurringTopics.RetainRecentDates(memory.GetValueOrDefault(key), now), now)));
        }

        if (before.PatternCounted is { } rejected && reply.State.PatternCounted is null && before.LastQuestionId == "pattern")
        {
            changes.Add(new ChatMemoryChange(RecurringTopics.MemoryKey(rejected)));
        }
        if (reply.State.PatternCounted is { } pattern && pattern != before.PatternCounted)
        {
            string key = RecurringTopics.MemoryKey(pattern);
            changes.Add(new ChatMemoryChange(key, RecurringTopics.Record(RecurringTopics.RetainRecentDates(memory.GetValueOrDefault(key), now), now)));
        }

        if (reply.State.RememberedExperiment != before.RememberedExperiment)
        {
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Experiment, reply.State.RememberedExperiment));
        }

        if (reply.State.NewPlan is { } plan && (plan != before.NewPlan || reply.State.NewEventCheckIn))
        {
            bool experiment = before.Protocol == CompanionProtocolContent.Experiment;
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.EventCheckIn, reply.State.NewEventCheckIn ? "1" : null));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Prediction, experiment ? reply.State.Prediction : null));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.PredictionRating, experiment
                ? reply.State.PredictionRating?.ToString(CultureInfo.InvariantCulture) : null));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Plan, plan));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.PlanAt,
                reply.State.PlanEpisodeTurn is not null && !reply.State.NewEventCheckIn
                    ? reply.State.OpenPlanAt : now.ToString("O", CultureInfo.InvariantCulture)));
        }
        else if (reply.State.PlanResolved && !before.PlanResolved && IsOpenedPlan(before, memory, openedUtc))
        {
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Plan));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.EventCheckIn));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.PlanAt));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Prediction));
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.PredictionRating));
        }

        if (reply.State.TraumaNotes is { } traumaNotes && traumaNotes != before.TraumaNotes)
        {
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.TraumaNotes, traumaNotes));
        }

        if (reply.State.UserName is { } name && name != before.UserName)
        {
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Name, name));
        }

        if (reply.Action is { Kind: DialogueActionKind.StartTechnique, TechniqueId: { } started })
        {
            changes.Add(new ChatMemoryChange(ChatMemoryKeys.Tried(started), Increment: true));
        }

        for (int i = before.HelpedPractices.Count; i < reply.State.HelpedPractices.Count; i++)
        {
            if (Enum.TryParse(reply.State.HelpedPractices[i], out TechniqueId helped) && Enum.IsDefined(helped))
            {
                changes.Add(new ChatMemoryChange(ChatMemoryKeys.Helped(helped), Increment: true));
            }
        }

        return changes;
    }

    private static bool IsOpenedPlan(CompanionState state, IReadOnlyDictionary<string, string> memory, DateTime openedUtc)
    {
        if (state.OpenPlan is not { } openedPlan || memory.GetValueOrDefault(ChatMemoryKeys.Plan) != openedPlan)
        {
            return false;
        }

        string? currentAt = memory.GetValueOrDefault(ChatMemoryKeys.PlanAt);
        // Older chats stored the plan text alone. Their plan had to predate the opening question by at least six hours.
        return state.OpenPlanAt is { } openPlanAt ? currentAt == openPlanAt
            : DateTime.TryParse(currentAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime decided)
                && openedUtc - decided.ToUniversalTime() >= PlanAskAfter;
    }

    private static CompanionState ValidateOpeningPlan(CompanionState state, IReadOnlyDictionary<string, string> memory, DateTime openedUtc, DateTime now)
    {
        if (state.OpenPlan is null || (IsOpenedPlan(state, memory, openedUtc)
            && DateTime.TryParse(memory.GetValueOrDefault(ChatMemoryKeys.PlanAt), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out DateTime decided)
            && now - decided.ToUniversalTime() <= PlanForgetAfter))
        {
            return state;
        }

        return CompanionDialogue.CloseStalePlanQuestion(state);
    }
}
