using Moq;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Pages.RunTests.TestResult;
using PsychologyApp.Presentation.Shared.Common;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class TestResultViewModelTests
{
    public TestResultViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    [Fact]
    public async Task PochebutResultDoesNotPlotOrCompareAttemptsWithTheOldKey()
    {
        var catalog = new Mock<ITestCatalogService>();
        var progress = new Mock<IUserProgressService>();
        QuestionnaireResultDetailService details = new();
        DateTime day = new(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        string? corrected = details.Serialize(new QuestionnaireResultDetail(
            TestIds.Pochebut, TestIds.PochebutKeyedAnalyzer, day, 60, null, []));
        progress.Setup(p => p.GetTestResultHistoryAsync(TestIds.Pochebut, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { Score = 2, CompletedAt = day, DetailJson = corrected },
                new() { Score = 34, CompletedAt = day.AddDays(-1) }
            });
        TestResultViewModel viewModel = new(
            new TestNavigationService(new Mock<INavigation>().Object),
            catalog.Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            progress.Object,
            new TestTrendResolver(new TestTrendService(catalog.Object, details)),
            new TestResultInfo { Score = 2, Interpretation = "Result", TestId = TestIds.Pochebut, AnalyzerId = TestIds.PochebutKeyedAnalyzer });

        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.ChartPoints.Count != 0);

        Assert.Equal(2, Assert.Single(viewModel.ChartPoints).Score);
        Assert.False(viewModel.HasTrendBadge);
        Assert.False(viewModel.HasTrendChart);
    }

    [Fact]
    public async Task LoadTrend_ShowsImproved_WhenScoreDecreased()
    {
        var navigation = new Mock<INavigation>();
        var navigationService = new TestNavigationService(navigation.Object);
        var catalog = new Mock<ITestCatalogService>();
        catalog
            .Setup(c => c.GetByIdAsync("beck", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDefinition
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
                SingleAnswer = true,
                ScoreDirection = ScoreDirection.LowerIsBetter
            });
        var progress = new Mock<IUserProgressService>();
        progress
            .Setup(p => p.GetTestResultHistoryAsync("beck", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { Score = 3, Summary = "Mild" },
                new() { Score = 8, Summary = "Moderate" }
            });

        TestResultViewModel viewModel = new(
            navigationService,
            catalog.Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            progress.Object,
            new TestTrendResolver(new TestTrendService(catalog.Object, new QuestionnaireResultDetailService())),
            new TestResultInfo
            {
                Score = 3,
                Interpretation = "Mild",
                TestId = "beck"
            });

        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.HasTrendBadge);

        Assert.True(viewModel.HasTrendBadge);
        Assert.Equal(TestTrendKind.Improved, viewModel.TrendKind);
        Assert.Equal(AppStrings.TestResultImproved, viewModel.TrendText);
    }

    [Fact]
    public async Task LoadTrend_ShowsImproved_WhenScoreIncreased_AndHigherIsBetter()
    {
        var navigation = new Mock<INavigation>();
        var navigationService = new TestNavigationService(navigation.Object);
        var catalog = new Mock<ITestCatalogService>();
        catalog
            .Setup(c => c.GetByIdAsync("who5", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestDefinition
            {
                TestId = "who5",
                Title = "WHO-5",
                Subtitle = "Sub",
                Description = "Desc",
                Comment = "Note",
                Algorithm = ["Step"],
                Kind = TestKind.Questionnaire,
                AnalyzerId = "who5",
                Questions = [],
                SingleAnswer = true,
                ScoreDirection = ScoreDirection.HigherIsBetter
            });
        var progress = new Mock<IUserProgressService>();
        progress
            .Setup(p => p.GetTestResultHistoryAsync("who5", It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TestResultDTO>
            {
                new() { Score = 20, Summary = "Good" },
                new() { Score = 10, Summary = "Low" }
            });

        TestResultViewModel viewModel = new(
            navigationService,
            catalog.Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            progress.Object,
            new TestTrendResolver(new TestTrendService(catalog.Object, new QuestionnaireResultDetailService())),
            new TestResultInfo
            {
                Score = 20,
                Interpretation = "Good",
                TestId = "who5"
            });

        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.HasTrendBadge);

        Assert.True(viewModel.HasTrendBadge);
        Assert.Equal(TestTrendKind.Improved, viewModel.TrendKind);
        Assert.Equal(AppStrings.TestResultImproved, viewModel.TrendText);
    }

    [Fact]
    public async Task TryTechniqueCommand_NavigatesToTechnique()
    {
        var navigation = new Mock<INavigation>();
        var tracking = new TechniqueTrackingNavigationService(navigation.Object);
        var catalog = new Mock<ITestCatalogService>();
        var progress = new Mock<IUserProgressService>();

        TestResultViewModel viewModel = new(
            tracking,
            catalog.Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            progress.Object,
            new TestTrendResolver(new TestTrendService(catalog.Object, new QuestionnaireResultDetailService())),
            new TestResultInfo
            {
                Score = 5,
                Interpretation = "Moderate",
                RecommendedTechnique = TechniqueId.Polarity
            });

        viewModel.TryTechniqueCommand.Execute(null);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => tracking.LastTechniqueId is not null);

        Assert.Equal(TechniqueId.Polarity, tracking.LastTechniqueId);
    }

    [Fact]
    public async Task UrgentResultOffersHelpAndHidesPracticeActions()
    {
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.GoToCrisisHubAsync()).Returns(Task.CompletedTask);
        var catalog = new Mock<ITestCatalogService>();
        TestResultViewModel viewModel = new(
            navigation.Object,
            catalog.Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            Mock.Of<IUserProgressService>(),
            new TestTrendResolver(new TestTrendService(catalog.Object, new QuestionnaireResultDetailService())),
            new TestResultInfo { NeedsUrgentHelp = true, RecommendedTechnique = TechniqueId.Grounding });

        Assert.True(viewModel.NeedsUrgentHelp);
        Assert.False(viewModel.HasRecommendation);
        Assert.False(viewModel.ShowExplorePractice);
        Assert.False(viewModel.TryTechniqueCommand.CanExecute(null));
        Assert.False(viewModel.ExplorePracticeCommand.CanExecute(null));

        viewModel.TryTechniqueCommand.Execute(null);
        viewModel.ExplorePracticeCommand.Execute(null);
        await ViewModels.VmTestHelpers.RunAsync(viewModel.OpenUrgentHelpCommand);

        navigation.Verify(n => n.GoToTechniqueAsync(It.IsAny<TechniqueId>()), Times.Never);
        navigation.Verify(n => n.GoToPracticeTabAsync(), Times.Never);
        navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
    }

    [Fact]
    public void PreferenceProfileResult_ShowsProfileInsteadOfNumericScoreOrTrend()
    {
        Mock<INavigation> navigation = new();
        Mock<IUserProgressService> progress = new();
        TestResultViewModel viewModel = new(
            new TestNavigationService(navigation.Object),
            new Mock<ITestCatalogService>().Object,
            TechniqueCatalogTestHelper.CreateGateway(),
            TestRunTestHelpers.CreateRetakeOperations(),
            progress.Object,
            new TestTrendResolver(new TestTrendService(new Mock<ITestCatalogService>().Object, new QuestionnaireResultDetailService())),
            new TestResultInfo
            {
                Score = 3,
                AnalyzerId = "preferences16",
                TestId = "preferences16",
                Interpretation = "ignored"
            });

        Assert.Equal("ISTJ", viewModel.ScoreTitle);
        Assert.Equal(AppStrings.Personality16TypeName("ISTJ"), viewModel.Interpretation);
        Assert.False(viewModel.HasTrendBadge);
        Assert.False(viewModel.HasTrendChart);
        progress.Verify(p => p.GetTestResultHistoryAsync("preferences16", It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class TechniqueTrackingNavigationService(INavigation navigation) : TestNavigationService(navigation)
    {
        public TechniqueId? LastTechniqueId { get; private set; }

        public override Task GoToTechniqueAsync(TechniqueId techniqueId)
        {
            LastTechniqueId = techniqueId;
            return Task.CompletedTask;
        }
    }
}
