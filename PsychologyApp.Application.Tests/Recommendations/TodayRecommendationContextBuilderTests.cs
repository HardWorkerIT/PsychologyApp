using Moq;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Practice;
using Xunit;

namespace PsychologyApp.Application.Tests.Recommendations;

public sealed class TodayRecommendationContextBuilderTests
{
    [Fact]
    public async Task AnIneligibleLatestTestDoesNotHideThePreviousEligibleResult()
    {
        TimeProvider time = new LocalMidnightClock();
        DateTime now = time.GetUtcNow().UtcDateTime;
        TestResultDTO ipip = new() { TestId = "ipip_attention", Score = 35, CompletedAt = now.AddHours(-1) };
        TestResultDTO gad = new() { TestId = "gad7", Score = 11, CompletedAt = now.AddDays(-1) };
        Mock<IUserProgressService> progress = CreateProgress();
        progress.Setup(p => p.GetMostRecentTestResultAsync(TimeSpan.FromDays(7), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ipip);
        progress.Setup(p => p.GetTestResultsBetweenAsync(now.AddDays(-7), now, 1000, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ipip, gad]);

        TodayRecommendationContext context = await TodayRecommendationContextBuilder.BuildAsync(
            progress.Object, OnboardingConcernKeys.Explore, timeProvider: time);
        TechniqueRecommendationService recommendations = new(time);

        Assert.Same(gad, context.RecentTestResult);
        Assert.Equal(TechniqueId.CheckTheFacts, recommendations.ResolveTodayTechnique(context).TechniqueId);
        Assert.NotEqual(TodayRecommendationSource.RecentTest,
            recommendations.ResolveTodayTechnique(context with { RecentTestResult = ipip }).Source);
    }

    [Fact]
    public async Task BuildAsync_AveragesSudsDropPerTechniqueWithEnoughSessions()
    {
        Mock<IUserProgressService> progress = CreateProgress();
        progress.Setup(p => p.GetRecentPracticeIntensityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<PracticeIntensitySample>)
            [
                new PracticeIntensitySample { ItemKey = TechniqueId.Breathing.ToString(), PreIntensity = 8, PostIntensity = 3 },
                new PracticeIntensitySample { ItemKey = TechniqueId.Breathing.ToString(), PreIntensity = 6, PostIntensity = 4 },
                new PracticeIntensitySample { ItemKey = TechniqueId.Grounding.ToString(), PreIntensity = 7, PostIntensity = 6 },
                // Only one session: not enough to trust the average yet.
                new PracticeIntensitySample { ItemKey = TechniqueId.SmallStep.ToString(), PreIntensity = 9, PostIntensity = 1 },
                // Missing a reading: excluded from the average entirely.
                new PracticeIntensitySample { ItemKey = TechniqueId.Breathing.ToString(), PreIntensity = 5, PostIntensity = null },
            ]);

        TodayRecommendationContext context = await TodayRecommendationContextBuilder.BuildAsync(
            progress.Object,
            OnboardingConcernKeys.Explore);

        Assert.NotNull(context.TechniqueEffectiveness);
        Assert.Equal(3.5, context.TechniqueEffectiveness![TechniqueId.Breathing.ToString()]);
        Assert.False(context.TechniqueEffectiveness.ContainsKey(TechniqueId.Grounding.ToString()));
        Assert.False(context.TechniqueEffectiveness.ContainsKey(TechniqueId.SmallStep.ToString()));
        progress.Verify(p => p.GetRecentPracticeIntensityAsync(300, It.IsAny<CancellationToken>()), Times.Once);
        progress.Verify(p => p.GetRecentSessionResultsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(9, 59, null)]
    [InlineData(10, 0, 2)]
    public async Task BuildAsync_UsesTheProvidersLocalMidnightForTheMood(int hour, int minute, int? expected)
    {
        Mock<IUserProgressService> progress = CreateProgress();
        progress.Setup(p => p.GetRecentMoodsAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MoodEntryDTO { MoodLevel = 2, RecordedAt = new DateTime(2026, 1, 2, hour, minute, 0, DateTimeKind.Utc) }]);

        TodayRecommendationContext context = await TodayRecommendationContextBuilder.BuildAsync(
            progress.Object, OnboardingConcernKeys.Explore, timeProvider: new LocalMidnightClock());

        Assert.Equal(expected, context.TodayMoodLevel);
    }

    private static Mock<IUserProgressService> CreateProgress()
    {
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetMostRecentTestResultAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TestResultDTO?)null);
        progress.Setup(p => p.GetRecentMoodsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MoodEntryDTO>)[]);
        progress.Setup(p => p.GetLastPracticeDatesAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<string, DateTime>)new Dictionary<string, DateTime>());
        progress.Setup(p => p.GetSessionDraftKeysAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlySet<string>)new HashSet<string>());
        progress.Setup(p => p.GetRecentPracticeIntensityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<PracticeIntensitySample>)[]);
        return progress;
    }

    private sealed class LocalMidnightClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("UTC+14", TimeSpan.FromHours(14), "UTC+14", "UTC+14");

        public override DateTimeOffset GetUtcNow() => new(2026, 1, 2, 11, 30, 0, TimeSpan.Zero);
    }
}
