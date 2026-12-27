using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Domain.Tests;
using System.Text.Json;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class ListSessionDraftCoordinatorTests
{
    [Fact]
    public async Task RemovingTheLastListItemDeletesTheDraft()
    {
        string key = TechniqueId.Paper.ToString();
        Mock<IUserProgressService> progress = new();
        PaperListDraftCoordinator coordinator = new(NullLogger<PaperListDraftCoordinator>.Instance);
        coordinator.Attach(key, progress.Object);

        await coordinator.SaveAsync([], paper => new PaperListDraftItem { Text = paper.Text });

        progress.Verify(p => p.DeleteSessionDraftAsync(key, It.IsAny<CancellationToken>()), Times.Once);
        progress.Verify(p => p.SaveSessionDraftAsync(key, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoadAsync_RestoresSavedItems()
    {
        string key = TechniqueId.Paper.ToString();
        string json = JsonSerializer.Serialize(new PaperListDraft
        {
            Items = [new PaperListDraftItem { Id = "1", Text = "Draft thought" }]
        });
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetSessionDraftAsync(key, It.IsAny<CancellationToken>())).ReturnsAsync(json);
        PaperListDraftCoordinator coordinator = new(NullLogger<PaperListDraftCoordinator>.Instance);
        coordinator.Attach(key, progress.Object);
        List<Paper> papers = [];

        await coordinator.LoadAsync(
            papers,
            item => new Paper { Id = item.Id, Text = item.Text },
            _ => { });

        Assert.Single(papers);
        Assert.Equal("Draft thought", papers[0].Text);
    }

    [Fact]
    public async Task SaveAsync_PersistsMappedItems()
    {
        string key = TechniqueId.Polarity.ToString();
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.SaveSessionDraftAsync(key, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        PolarityListDraftCoordinator coordinator = new(NullLogger<PolarityListDraftCoordinator>.Instance);
        coordinator.Attach(key, progress.Object);
        List<Polarity> polarities =
        [
            new Polarity { Id = "1", Positive = "Calm", Negative = "Anxious" }
        ];

        await coordinator.SaveAsync(
            polarities,
            item => new PolarityListDraftItem
            {
                Id = item.Id,
                Positive = item.Positive,
                Negative = item.Negative
            });

        progress.Verify(
            p => p.SaveSessionDraftAsync(
                key,
                It.Is<string>(payload => payload.Contains("Calm", StringComparison.Ordinal) && payload.Contains("Anxious", StringComparison.Ordinal)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

public sealed class TestModuleOperationsTests
{
    [Fact]
    public async Task RetakeAsync_GoesToRootAndStartsTest()
    {
        Mock<INavigation> navigation = new();
        RetakeTrackingNavigation navigationService = new(navigation.Object);
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "gad7",
            AnalyzerId = "gad7",
            Title = "GAD-7",
            Subtitle = "Sub",
            Description = "Desc",
            Comment = "Note",
            Algorithm = ["Step"],
            Kind = TestKind.LuscherStandard
        });
        TestRetakeOperations operations = TestRunTestHelpers.CreateRetakeOperations(catalog);

        await operations.RetakeAsync("gad7", catalog, navigationService);

        Assert.True(navigationService.WentToRoot);
        Assert.True(navigationService.StartedLuscherStandard);
    }

    [Fact]
    public async Task TestHistoryLoader_MapsEntriesAndTitle()
    {
        Mock<IUserProgressService> progress = new();
        DateTime completedAt = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        progress
            .Setup(p => p.GetTestResultHistoryAsync("beck", 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { TestId = "beck", Summary = "Mild", CompletedAt = completedAt }
            });
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "beck",
            Title = "Beck Inventory",
            Subtitle = "Sub",
            Description = "Desc",
            Comment = "Note",
            Algorithm = ["Step"],
            Kind = TestKind.Questionnaire
        });
        TestHistoryLoader loader = TestRunTestHelpers.CreateHistoryLoader(catalog);

        TestHistoryLoadResult result = await loader.LoadEntriesAsync(
            "beck",
            "Fallback",
            progress.Object,
            catalog);

        Assert.Equal("Beck Inventory", result.Title);
        Assert.Single(result.Entries);
        Assert.Equal("Mild", result.Entries[0].SummaryText);
    }

    [Fact]
    public async Task TestHistoryLoader_Uses_previous_completed_screen_when_an_attempt_was_skipped()
    {
        Mock<IUserProgressService> progress = new();
        DateTime now = DateTime.UtcNow;
        progress.Setup(p => p.GetTestResultHistoryAsync("pcptsd5", 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new() { TestId = "pcptsd5", Score = 2, CompletedAt = now },
                new() { TestId = "pcptsd5", Score = 0, CompletedAt = now.AddDays(-1),
                    DetailJson = """{"AnalyzerId":"pcptsd5_not_administered","Questions":[]}""" },
                new() { TestId = "pcptsd5", Score = 4, CompletedAt = now.AddDays(-2) }
            ]);
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "pcptsd5",
            AnalyzerId = "pcptsd5",
            Title = "PC-PTSD-5", Subtitle = "", Description = "", Comment = "", Algorithm = [],
            Kind = TestKind.Questionnaire,
            ScoreDirection = ScoreDirection.LowerIsBetter
        });

        TestHistoryLoadResult result = await TestRunTestHelpers.CreateHistoryLoader(catalog)
            .LoadEntriesAsync("pcptsd5", "PC-PTSD-5", progress.Object, catalog);

        Assert.Equal(TestTrendKind.Improved, result.Entries[0].TrendKind);
        Assert.Equal(TestTrendKind.None, result.Entries[1].TrendKind);
        Assert.Equal([4, 2], result.ChartPoints.Select(point => point.Score));
    }

    [Fact]
    public async Task TestHistoryLoader_DoesNotShowPackedProfileScoreAsTrendOrChart()
    {
        Mock<IUserProgressService> progress = new();
        DateTime completedAt = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        progress
            .Setup(p => p.GetTestResultHistoryAsync("preferences16", 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { TestId = "preferences16", Score = 3, CompletedAt = completedAt },
                new() { TestId = "preferences16", Score = 1295, CompletedAt = completedAt.AddDays(-7) }
            });
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "preferences16",
            AnalyzerId = "preferences16",
            Title = "16 personality profiles",
            Subtitle = "Preferences",
            Description = "Description",
            Comment = "Informal reflection quiz",
            Algorithm = ["Choose the option that feels closer"],
            Kind = TestKind.Questionnaire,
            ScoreDirection = ScoreDirection.None
        });
        TestHistoryLoader loader = TestRunTestHelpers.CreateHistoryLoader(catalog);

        TestHistoryLoadResult result = await loader.LoadEntriesAsync(
            "preferences16",
            "Fallback",
            progress.Object,
            catalog);

        Assert.Equal(2, result.Entries.Count);
        Assert.All(result.Entries, entry =>
        {
            Assert.False(entry.HasScore);
            Assert.False(entry.HasTrend);
        });
        Assert.Empty(result.ChartPoints);
    }

    [Fact]
    public async Task TestHistoryLoader_KeepsLegacyPochebutAnswersWithoutMixingTheirScores()
    {
        DateTime completed = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        QuestionnaireResultDetailService details = new();
        var oldDetail = new QuestionnaireResultDetail(TestIds.Pochebut, TestIds.Pochebut, completed, 60, null,
            [new QuestionnaireResultQuestion(17, "Sample question", [1], ["Yes"])]);
        var correctedDetail = oldDetail with { AnalyzerId = TestIds.PochebutKeyedAnalyzer };
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetTestResultHistoryAsync(TestIds.Pochebut, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { TestId = TestIds.Pochebut, Score = 2, CompletedAt = completed.AddDays(1), DetailJson = details.Serialize(correctedDetail) },
                new() { TestId = TestIds.Pochebut, Score = 34, CompletedAt = completed, DetailJson = details.Serialize(oldDetail) }
            });
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = TestIds.Pochebut,
            AnalyzerId = TestIds.PochebutKeyedAnalyzer,
            Title = "Pochebut",
            Subtitle = "Questionnaire",
            Description = "Description",
            Comment = "Note",
            Algorithm = [],
            Kind = TestKind.Questionnaire,
            ScoreDirection = ScoreDirection.LowerIsBetter
        });

        TestHistoryLoadResult result = await TestRunTestHelpers.CreateHistoryLoader(catalog)
            .LoadEntriesAsync(TestIds.Pochebut, "Pochebut", progress.Object, catalog);

        Assert.True(result.Entries[0].HasScore);
        Assert.False(result.Entries[0].HasTrend);
        Assert.False(result.Entries[1].HasScore);
        Assert.Equal("Yes", Assert.Single(Assert.Single(result.Entries[1].Detail!.Questions).SelectedAnswerTexts));
        Assert.Equal(2, Assert.Single(result.ChartPoints).Score);
    }

    [Fact]
    public async Task TestsListLoader_SetsHasMultipleResults()
    {
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, TestResultDTO>(StringComparer.Ordinal)
            {
                ["beck"] = new() { Summary = "Mild" }
            });
        progress
            .Setup(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>(StringComparer.Ordinal) { ["beck"] = 2 });
        FakeTestCatalogService catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "beck",
            Title = "Beck",
            Subtitle = "Sub",
            Description = "Desc",
            Comment = "Note",
            Algorithm = ["Step"],
            Kind = TestKind.Questionnaire,
            AnalyzerId = "beck",
            Questions = [],
            SingleAnswer = true
        });
        Mock<INavigation> navigation = new();
        TestNavigationService navigationService = new(navigation.Object);
        TestsListLoader loader = TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog);

        IReadOnlyList<TestItem> items = (await loader.LoadItemsAsync(
            navigationService,
            _ => Task.CompletedTask)).Items;

        Assert.Single(items);
        Assert.True(items[0].HasMultipleResults);
    }

    private sealed class RetakeTrackingNavigation(INavigation navigation) : TestNavigationService(navigation)
    {
        public bool WentToRoot { get; private set; }
        public bool StartedLuscherStandard { get; private set; }

        public override Task GoToRootAsync()
        {
            WentToRoot = true;
            return Task.CompletedTask;
        }

        public override Task GoToStandardTestAsync()
        {
            StartedLuscherStandard = true;
            return Task.CompletedTask;
        }
    }
}
