using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Application.Recommendations;

public interface ITechniqueRecommendationService
{
    TechniqueId ResolveFromOnboardingConcern(string concern);

    TodayRecommendationDecision ResolveTodayTechnique(TodayRecommendationContext context);

    TechniqueId ResolveNextAfterCompletion(TodayRecommendationContext context, TechniqueId completedTechniqueId);

}

public sealed class TechniqueRecommendationService(TimeProvider? timeProvider = null) : ITechniqueRecommendationService
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    // A newcomer gets the first entry that was never tried, so the list opens with the gentlest practices.
    private static readonly TechniqueId[] ExploreRotation =
    [
        TechniqueId.Grounding,
        TechniqueId.Breathing,
        TechniqueId.SmallStep,
        TechniqueId.ImplementationIntention,
        TechniqueId.ThoughtDefusion,
        TechniqueId.SelfCompassion,
        TechniqueId.ThoughtRecord,
        TechniqueId.PauseBeforeReaction,
        TechniqueId.OppositeAction,
        TechniqueId.ProblemSolving,
        TechniqueId.CheckTheFacts,
        TechniqueId.WorryTime,
        TechniqueId.MuscleRelax,
        TechniqueId.BusyMind,
        TechniqueId.SensoryComfort,
        TechniqueId.UrgeSurfing,
        TechniqueId.Observer,
        TechniqueId.MoneyWorryPlan,
        TechniqueId.NewsCheckPlan,
        TechniqueId.HabitRestartPlan,
        TechniqueId.FeedbackReview,
        TechniqueId.ConnectionStepPlan

    ];

    private static readonly TechniqueId[] AnxietyPool =
    [
        TechniqueId.Grounding,
        TechniqueId.Breathing,
        TechniqueId.ThoughtDefusion,
        TechniqueId.ThoughtRecord,
        TechniqueId.ProblemSolving,
        TechniqueId.CheckTheFacts,
        TechniqueId.WorryTime,
        TechniqueId.SensoryComfort,
        TechniqueId.Observer
    ];

    private static readonly TechniqueId[] BodyPool =
    [
        TechniqueId.Grounding,
        TechniqueId.Breathing,
        TechniqueId.ThoughtDefusion,
        TechniqueId.MuscleRelax,
        TechniqueId.SensoryComfort
    ];

    private static readonly TechniqueId[] MoodPool =
    [
        TechniqueId.SmallStep,
        TechniqueId.ImplementationIntention,
        TechniqueId.ThoughtRecord,
        TechniqueId.SelfCompassion,
        TechniqueId.ThoughtDefusion,
        TechniqueId.ProblemSolving
    ];

    private static readonly TechniqueId[] LowMoodPool =
    [
        TechniqueId.Breathing,
        TechniqueId.Grounding,
        TechniqueId.SmallStep,
        TechniqueId.SelfCompassion,
        TechniqueId.ThoughtDefusion
    ];

    public TechniqueId ResolveFromOnboardingConcern(string concern) => concern switch
    {
        OnboardingConcernKeys.Anxiety => TechniqueId.Grounding,
        // Grounding: when the body signals stress, the first step is back to the senses, not into a painful experience.
        OnboardingConcernKeys.Body => TechniqueId.Grounding,
        OnboardingConcernKeys.Mood => TechniqueId.SmallStep,
        // The very first practice is the gentlest, whatever the day: rotating by date could open with a painful memory.
        _ => ExploreRotation[0]
    };

    public TodayRecommendationDecision ResolveTodayTechnique(TodayRecommendationContext context)
    {
        if (context.DraftTechniqueId is TechniqueId draftId)
        {
            return new TodayRecommendationDecision(draftId, TodayRecommendationSource.SessionDraft);
        }

        DateTimeOffset now = _time.GetLocalNow();
        DateTime nowUtc = now.UtcDateTime;
        DateOnly today = DateOnly.FromDateTime(now.DateTime);
        if (context.RecentTestResult is { Score: not null } test
            && test.CompletedAt >= nowUtc.AddDays(-7)
            && test.CompletedAt <= nowUtc
            && RecommendFromTest(test) is TechniqueId fromTest)
        {
            return new TodayRecommendationDecision(fromTest, TodayRecommendationSource.RecentTest, test.TestId);
        }

        if (context.TodayMoodLevel is int mood && mood <= 2)
        {
            TechniqueId picked = PickFromPool(LowMoodPool, context.LastPracticeDatesUtc, context.TechniqueEffectiveness, today, _time.LocalTimeZone);
            return new TodayRecommendationDecision(picked, TodayRecommendationSource.LowMood);
        }

        if (context.ActiveProgramType is TherapyProgramType programType && context.ActiveProgramWeek > 0)
        {
            IReadOnlyList<TechniqueId> programPool =
                TherapyProgramCatalog.ResolvePool(programType, context.ActiveProgramWeek);
            TechniqueId fromProgram = PickFromPool(programPool, context.LastPracticeDatesUtc, context.TechniqueEffectiveness, today, _time.LocalTimeZone);
            return new TodayRecommendationDecision(fromProgram, TodayRecommendationSource.OnboardingConcern);
        }

        TechniqueId[] pool = ResolveConcernPool(context.Concern);
        TechniqueId fromPool = PickFromPool(pool, context.LastPracticeDatesUtc, context.TechniqueEffectiveness, today, _time.LocalTimeZone);
        TodayRecommendationSource source = context.Concern == OnboardingConcernKeys.Explore
            ? TodayRecommendationSource.Explore
            : TodayRecommendationSource.OnboardingConcern;
        return new TodayRecommendationDecision(fromPool, source);
    }

    internal static TechniqueId? RecommendFromTest(TestResultDTO? test) =>
        test is { Score: int score } && TestScoreInterpreter.IsKnownAnalyzer(test.TestId)
            ? TestScoreRecommendation.RecommendTechnique(test.TestId, score)
            : null;

    public TechniqueId ResolveNextAfterCompletion(
        TodayRecommendationContext context,
        TechniqueId completedTechniqueId)
    {
        TechniqueId[] pool;
        if (context.TodayMoodLevel is int mood && mood <= 2)
        {
            pool = LowMoodPool;
        }
        else if (context.ActiveProgramType is TherapyProgramType programType && context.ActiveProgramWeek > 0)
        {
            pool = TherapyProgramCatalog.ResolvePool(programType, context.ActiveProgramWeek).ToArray();
        }
        else
        {
            pool = ResolveConcernPool(context.Concern);
        }

        TechniqueId[] filtered = pool
            .Where(id => id != completedTechniqueId)
            .ToArray();

        if (filtered.Length == 0)
        {
            filtered = ExploreRotation
                .Where(id => id != completedTechniqueId)
                .ToArray();
        }

        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        return PickFromPool(filtered, context.LastPracticeDatesUtc, context.TechniqueEffectiveness, today, _time.LocalTimeZone);
    }


    private static TechniqueId[] ResolveConcernPool(string concern) => concern switch
    {
        OnboardingConcernKeys.Anxiety => AnxietyPool,
        OnboardingConcernKeys.Body => BodyPool,
        OnboardingConcernKeys.Mood => MoodPool,
        _ => ExploreRotation
    };

    /// <summary>
    /// Prefers techniques that have measurably helped this person before (higher average SUDS drop);
    /// among ties or unproven techniques, prefers never/least-recently practiced. Avoids yesterday's or
    /// today's pick when an alternative exists.
    /// </summary>
    public static TechniqueId PickFromPool(
        IReadOnlyList<TechniqueId> pool,
        IReadOnlyDictionary<string, DateTime>? lastPracticeDatesUtc,
        IReadOnlyDictionary<string, double>? effectiveness = null,
        DateOnly? todayOverride = null,
        TimeZoneInfo? timeZone = null)
    {
        if (pool.Count == 0)
        {
            return TechniqueId.Grounding;
        }

        if (pool.Count == 1 || (lastPracticeDatesUtc is null && effectiveness is null))
        {
            return pool[0];
        }

        TimeZoneInfo localZone = timeZone ?? TimeZoneInfo.Local;
        DateOnly today = todayOverride ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, localZone));
        DateOnly yesterday = today.AddDays(-1);

        RankedPractice best = ReadRank(pool[0]);
        RankedPractice? second = null;
        RankedPractice? bestNotRecent = IsRecent(best) ? null : best;

        for (int i = 1; i < pool.Count; i++)
        {
            RankedPractice candidate = ReadRank(pool[i]);
            if (candidate.RanksBefore(best))
            {
                second = best;
                best = candidate;
            }
            else if (second is not { } runnerUp || candidate.RanksBefore(runnerUp))
            {
                second = candidate;
            }

            if (!IsRecent(candidate)
                && (bestNotRecent is not { } previous || candidate.RanksBefore(previous)))
            {
                bestNotRecent = candidate;
            }
        }

        // When every practice is recent, skip the top pick and use the runner-up.
        return (bestNotRecent ?? second ?? best).Id;

        bool IsRecent(RankedPractice practice) => practice.LastDate == yesterday || practice.LastDate == today;

        RankedPractice ReadRank(TechniqueId id)
        {
            string key = Enum.GetName(id) ?? id.ToString();
            DateOnly lastDate = lastPracticeDatesUtc?.TryGetValue(key, out DateTime utc) == true
                ? TodayRecommendationContextBuilder.ToLocalDay(utc, localZone)
                : DateOnly.MinValue;
            return new RankedPractice(id, effectiveness?.GetValueOrDefault(key) ?? 0, lastDate);
        }
    }

    private readonly record struct RankedPractice(TechniqueId Id, double Effectiveness, DateOnly LastDate)
    {
        // A strict comparison keeps catalog order when both scores and dates are equal.
        public bool RanksBefore(RankedPractice other)
        {
            int scoreOrder = Effectiveness.CompareTo(other.Effectiveness);
            return scoreOrder > 0 || (scoreOrder == 0 && LastDate < other.LastDate);
        }
    }
}
