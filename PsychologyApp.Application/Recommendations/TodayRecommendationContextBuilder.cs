using PsychologyApp.Application.ClinicalCare;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Practice;

namespace PsychologyApp.Application.Recommendations;

public static class TodayRecommendationContextBuilder
{
    private static readonly string[] CatalogTechniqueKeys =
        Enum.GetNames<TechniqueId>();

    /// <summary>A technique needs at least this many completed sessions with both SUDS readings before its
    /// average is trusted enough to steer recommendations.</summary>
    private const int MinSessionsForEffectivenessSignal = 2;

    private const int SessionHistoryLimit = 300;

    public static Task<TodayRecommendationContext> BuildAsync(
        IUserProgressService progress,
        string concern,
        CancellationToken cancellationToken = default,
        TimeProvider? timeProvider = null) =>
        BuildAsync(progress, concern, clinicalCare: null, cancellationToken, timeProvider);

    public static async Task<TodayRecommendationContext> BuildAsync(
        IUserProgressService progress,
        string concern,
        IClinicalCareService? clinicalCare,
        CancellationToken cancellationToken = default,
        TimeProvider? timeProvider = null)
    {
        Task<TestResultDTO?> recentTestTask =
            progress.GetMostRecentTestResultAsync(TimeSpan.FromDays(7), cancellationToken);
        Task<IReadOnlyList<MoodEntryDTO>> moodsTask =
            progress.GetRecentMoodsAsync(1, cancellationToken);
        Task<IReadOnlyDictionary<string, DateTime>> datesTask =
            progress.GetLastPracticeDatesAsync(CatalogTechniqueKeys, cancellationToken);
        Task<IReadOnlySet<string>> draftsTask =
            progress.GetSessionDraftKeysAsync(CatalogTechniqueKeys, cancellationToken);
        Task<IReadOnlyList<PracticeIntensitySample>> sessionResultsTask =
            progress.GetRecentPracticeIntensityAsync(SessionHistoryLimit, cancellationToken);
        Task<TherapyProgramStateDTO?>? programTask = clinicalCare is null
            ? null
            : LoadProgramForRecommendationAsync(clinicalCare, cancellationToken);

        if (programTask is null)
        {
            await Task.WhenAll(recentTestTask, moodsTask, datesTask, draftsTask, sessionResultsTask).ConfigureAwait(false);
        }
        else
        {
            await Task.WhenAll(recentTestTask, moodsTask, datesTask, draftsTask, sessionResultsTask, programTask).ConfigureAwait(false);
        }

        int? todayMood = null;
        IReadOnlyList<MoodEntryDTO> moods = await moodsTask.ConfigureAwait(false);
        TimeProvider time = timeProvider ?? TimeProvider.System;
        if (moods.Count > 0
            && ToLocalDay(moods[0].RecordedAt, time.LocalTimeZone) == DateOnly.FromDateTime(time.GetLocalNow().DateTime))
        {
            todayMood = moods[0].MoodLevel;
        }

        TechniqueId? draftTechniqueId = null;
        foreach (string key in await draftsTask.ConfigureAwait(false))
        {
            if (Enum.TryParse(key, out TechniqueId techniqueId))
            {
                draftTechniqueId = techniqueId;
                break;
            }
        }

        TestResultDTO? recentTest = await recentTestTask.ConfigureAwait(false);
        if (draftTechniqueId is null && recentTest is not null
            && TechniqueRecommendationService.RecommendFromTest(recentTest) is null)
        {
            DateTime now = time.GetUtcNow().UtcDateTime;
            IReadOnlyList<TestResultDTO> recentResults = await progress.GetTestResultsBetweenAsync(
                now.AddDays(-7), now, cancellationToken: cancellationToken).ConfigureAwait(false);
            recentTest = recentResults.FirstOrDefault(result => TechniqueRecommendationService.RecommendFromTest(result) is not null);
        }

        TherapyProgramStateDTO? program = programTask is null ? null : await programTask.ConfigureAwait(false);
        IReadOnlyDictionary<string, double> effectiveness = ComputeEffectiveness(await sessionResultsTask.ConfigureAwait(false));

        return new TodayRecommendationContext(
            concern,
            recentTest,
            todayMood,
            await datesTask.ConfigureAwait(false),
            draftTechniqueId,
            program?.IsActive == true ? program.ProgramType : null,
            program?.IsActive == true ? program.CurrentWeek : 0,
            effectiveness);
    }

    internal static DateOnly ToLocalDay(DateTime utc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc, zone));

    private static async Task<TherapyProgramStateDTO?> LoadProgramForRecommendationAsync(
        IClinicalCareService clinicalCare,
        CancellationToken cancellationToken)
    {
        try
        {
            return await clinicalCare.GetActiveProgramAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceWarning(
                "Optional therapy program lookup failed ({0}); using the onboarding concern instead.",
                error.GetType().Name);
            return null;
        }
    }

    /// <summary>Average drop in tension (pre minus post SUDS) per technique key, for techniques practiced
    /// often enough that the average means something.</summary>
    private static IReadOnlyDictionary<string, double> ComputeEffectiveness(IReadOnlyList<PracticeIntensitySample> sessions)
    {
        Dictionary<string, List<int>> deltasByItem = new(StringComparer.Ordinal);
        foreach (PracticeIntensitySample session in sessions)
        {
            if (session.PreIntensity is not (>= 0 and <= 10) || session.PostIntensity is not (>= 0 and <= 10))
            {
                continue;
            }

            if (!deltasByItem.TryGetValue(session.ItemKey, out List<int>? deltas))
            {
                deltas = [];
                deltasByItem[session.ItemKey] = deltas;
            }

            deltas.Add(session.PreIntensity!.Value - session.PostIntensity!.Value);
        }

        Dictionary<string, double> effectiveness = new(StringComparer.Ordinal);
        foreach ((string itemKey, List<int> deltas) in deltasByItem)
        {
            if (deltas.Count >= MinSessionsForEffectivenessSignal)
            {
                effectiveness[itemKey] = deltas.Average();
            }
        }

        return effectiveness;
    }
}
