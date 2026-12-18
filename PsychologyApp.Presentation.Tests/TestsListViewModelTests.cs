using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Pages.RunTests.TestsList;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class TestsListViewModelTests
{
    [Fact]
    public async Task SlowDatabaseStartupDoesNotConsumeTheCatalogLoadTimeout()
    {
        DatabaseReadySignal database = new();
        var catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "beck", Title = "Beck", Subtitle = "Questionnaire", Description = "Description",
            Comment = "Note", Algorithm = [], Kind = TestKind.Questionnaire
        });
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, TestResultDTO>());
        progress.Setup(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>());
        TestsListViewModel viewModel = new(
            new TestNavigationService(new Mock<INavigation>().Object), database,
            TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog),
            Options.Create(new AppSettings { MiddleTimeoutMs = 250 }), NullLogger<TestsListViewModel>.Instance);

        Task load = viewModel.EnsureInitializedAsync();
        await Task.Delay(350);
        database.SignalReady();
        await load.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal("beck", Assert.Single(viewModel.TestItemCollection).TestId);
    }

    [Fact]
    public async Task DatabaseReadinessMustBeConfirmedAgainAfterReset()
    {
        DatabaseReadySignal signal = new();
        signal.SignalReady();
        signal.Reset();

        Task wait = signal.WaitAsync();
        Assert.False(wait.IsCompleted);

        signal.SignalReady();
        await wait.WaitAsync(TimeSpan.FromSeconds(3));
    }

    public TestsListViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TestCatalogRecoversAfterCancellationOrADatabaseStartupFailure(bool databaseFailed)
    {
        DatabaseReadySignal databaseReady = new();
        var progress = new Mock<IUserProgressService>();
        progress.Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, TestResultDTO>());
        progress.Setup(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>());
        var catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "beck",
            Title = "Beck",
            Subtitle = "Sub",
            Description = "Desc",
            Comment = "Note",
            Algorithm = ["Step"],
            Kind = TestKind.Questionnaire,
            Questions = [],
            SingleAnswer = true
        });
        TestsListViewModel viewModel = new(
            new TestNavigationService(new Mock<INavigation>().Object),
            databaseReady,
            TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog),
            Options.Create(new AppSettings()),
            NullLogger<TestsListViewModel>.Instance);

        if (databaseFailed)
        {
            Task retryRequested = databaseReady.SignalFailureAndWaitForRetryAsync(new IOException("Database unavailable"));
            await viewModel.EnsureInitializedAsync();
            Assert.True(viewModel.IsFail);

            Assert.IsType<AsyncCommand>(viewModel.Reload).Execute(null);
            await retryRequested.WaitAsync(TimeSpan.FromSeconds(3));
        }
        else
        {
            Task firstLoad = viewModel.EnsureInitializedAsync();
            Assert.IsType<Command>(viewModel.Cancel).Execute(null);
            await firstLoad;
            Assert.False(viewModel.IsLoadingOverlayVisible);
        }

        databaseReady.SignalReady();
        await viewModel.EnsureInitializedAsync();

        Assert.True(viewModel.HasInitialized);
        Assert.Equal("beck", Assert.Single(viewModel.TestItemCollection).TestId);
    }

    [Fact]
    public async Task ReturningToCatalogShowsTheFirstSavedResultOnTheSameCard()
    {
        var progress = new Mock<IUserProgressService>();
        Dictionary<string, TestResultDTO> latest = [];
        progress.Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => latest);
        progress.Setup(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>());
        var catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "sample",
            Title = "Sample",
            Subtitle = "Sample test",
            Description = "Sample description",
            Comment = "Sample comment",
            Algorithm = [],
            Kind = TestKind.Questionnaire,
            Questions = []
        });
        TestsListViewModel viewModel = new(
            new TestNavigationService(new Mock<INavigation>().Object),
            TestDatabaseReady.CreateSignaled(),
            TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog),
            Options.Create(new AppSettings()),
            NullLogger<TestsListViewModel>.Instance);

        await viewModel.RefreshOnAppearingAsync();
        TestItem card = Assert.Single(viewModel.TestItemCollection);
        Assert.False(card.HasLastResult);

        latest["sample"] = new TestResultDTO { TestId = "sample", Summary = "First result", CompletedAt = DateTime.UtcNow };
        await viewModel.RefreshOnAppearingAsync();

        Assert.Same(card, Assert.Single(viewModel.TestItemCollection));
        Assert.True(card.HasLastResult);
        Assert.Contains("First result", card.LastResultSummary);
    }

    [Fact]
    public async Task A_short_luscher_result_reads_in_the_current_language()
    {
        // Saved in Chinese, the summary stayed "蓝色 / 红色" on the German list; the stored colour codes are named anew.
        var progress = new Mock<IUserProgressService>();
        var catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
        {
            TestId = "luscher_brief",
            Title = "Lüscher",
            Subtitle = "Sub",
            Description = "Desc",
            Comment = "Note",
            Algorithm = ["Step"],
            Kind = TestKind.Questionnaire,
            Questions = [],
            SingleAnswer = true
        });
        progress
            .Setup(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, TestResultDTO>(StringComparer.Ordinal)
            {
                ["luscher_brief"] = new TestResultDTO
                {
                    TestId = "luscher_brief",
                    Summary = "蓝色 / 红色",
                    DetailJson = "{\"first\":{\"code\":\"#0000FF\",\"name\":\"蓝色\"},\"second\":{\"code\":\"#FF0000\",\"name\":\"红色\"}}",
                    CompletedAt = DateTime.UtcNow
                }
            });
        progress
            .Setup(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>(StringComparer.Ordinal));

        AppStrings.LanguageOverride = "de";
        TestsListViewModel viewModel = new(
            new TestNavigationService(new Mock<INavigation>().Object),
            TestDatabaseReady.CreateSignaled(),
            TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog),
            Options.Create(new AppSettings()),
            NullLogger<TestsListViewModel>.Instance);
        await viewModel.EnsureInitializedAsync();
        string? summary = viewModel.TestItemCollection[0].LastResultSummary;
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;

        Assert.Contains("Blau / Rot", summary);
    }

    [Fact]
    public async Task InitAsync_LoadsCatalogAndEnrichesLatestResult()
    {
        var navigation = new Mock<INavigation>();
        var navigationService = new TestNavigationService(navigation.Object);
        var progress = new Mock<IUserProgressService>();
        var catalog = new FakeTestCatalogService().WithCatalog(new TestDefinition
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

        progress
            .Setup(p => p.GetLatestTestResultsAsync(It.Is<IReadOnlyList<string>>(ids => ids.Contains("beck")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, TestResultDTO>(StringComparer.Ordinal)
            {
                ["beck"] = new TestResultDTO { TestId = "beck", Score = 5, Summary = "Mild", CompletedAt = DateTime.UtcNow }
            });
        progress
            .Setup(p => p.GetTestResultCountsAsync(It.Is<IReadOnlyList<string>>(ids => ids.Contains("beck")), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, int>(StringComparer.Ordinal) { ["beck"] = 2 });

        TestsListViewModel viewModel = new(
            navigationService,
            TestDatabaseReady.CreateSignaled(),
            TestRunTestHelpers.CreateTestsListLoader(progress.Object, catalog),
            Options.Create(new AppSettings()),
            NullLogger<TestsListViewModel>.Instance);

        await viewModel.EnsureInitializedAsync();
        await viewModel.EnsureInitializedAsync();

        Assert.True(viewModel.HasInitialized);
        Assert.Single(viewModel.TestItemCollection);
        Assert.Equal("Beck", viewModel.TestItemCollection[0].Title);
        Assert.True(viewModel.TestItemCollection[0].HasLastResult);
        Assert.True(viewModel.TestItemCollection[0].HasMultipleResults);

        progress.Verify(p => p.GetLatestTestResultsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Once);
        progress.Verify(p => p.GetTestResultCountsAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Once);
        progress.Verify(p => p.GetLatestTestResultAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        progress.Verify(p => p.GetTestResultHistoryAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

public sealed class DatabaseReadySignalTests
{
    [Fact]
    public async Task TwoRetryTapsJoinTheSameAttemptAndBothScreensWaitForReadiness()
    {
        DatabaseReadySignal signal = new();
        Task firstLoad = signal.WaitAsync();
        Task retryRequested = signal.SignalFailureAndWaitForRetryAsync(new IOException("Database unavailable"));
        await Assert.ThrowsAsync<IOException>(() => firstLoad);

        signal.RequestRetry();
        await retryRequested.WaitAsync(TimeSpan.FromSeconds(3));
        Task practiceLoad = signal.WaitAsync();
        signal.RequestRetry();
        Task testLoad = signal.WaitAsync();
        Assert.False(practiceLoad.IsCompleted);
        Assert.False(testLoad.IsCompleted);

        signal.SignalReady();
        await Task.WhenAll(practiceLoad, testLoad).WaitAsync(TimeSpan.FromSeconds(3));
    }
}
