using Moq;
using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Pages.ReadArticles.ArticleReader;
using PsychologyApp.Presentation.Pages.ReadArticles.Articles;
using PsychologyApp.Presentation.Pages.ReadArticles.Courses;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class LibraryCatalogRefreshTests
{
    [Fact]
    public async Task Failed_course_refresh_disables_stale_actions_until_retry()
    {
        Course course = ArticleContent.Courses(AppStrings.Language)[0];
        var reading = new Mock<IReadingService>();
        reading.SetupSequence(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadingState())
            .ThrowsAsync(new IOException("Course progress unavailable"))
            .ReturnsAsync(new ReadingState());
        var progress = new Mock<IUserProgressService>();
        progress.Setup(service => service.GetTestResultHistoryAsync(course.TestId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var viewModel = new CourseViewModel(new TestNavigationService(Mock.Of<INavigation>()), reading.Object,
            progress.Object, Mock.Of<IDialogService>(), ReadyDatabase(), course.Id);

        await viewModel.RefreshAsync();
        Assert.True(viewModel.CanAct);
        await viewModel.RefreshAsync();
        Assert.True(viewModel.IsLoadFailed);
        Assert.False(viewModel.CanAct);
        Assert.Empty(viewModel.Days);
        await viewModel.RefreshAsync();
        Assert.False(viewModel.IsLoadFailed);
        Assert.True(viewModel.CanAct);
    }

    [Fact]
    public async Task ASlowOrFailedMeasurementHistoryDoesNotBlockTheCourse()
    {
        Course course = ArticleContent.Courses(AppStrings.Language)[0];
        var reading = new Mock<IReadingService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ReadingState());
        var progress = new Mock<IUserProgressService>();
        var history = new TaskCompletionSource<IReadOnlyList<TestResultDTO>>(TaskCreationOptions.RunContinuationsAsynchronously);
        progress.Setup(service => service.GetTestResultHistoryAsync(course.TestId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(history.Task);
        var viewModel = new CourseViewModel(new TestNavigationService(Mock.Of<INavigation>()), reading.Object,
            progress.Object, Mock.Of<IDialogService>(), ReadyDatabase(), course.Id);

        Task refresh = viewModel.RefreshAsync();
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => !viewModel.IsLoading);
        Assert.True(viewModel.CanAct);
        Assert.False(refresh.IsCompleted);
        Assert.NotEmpty(viewModel.Days);

        history.SetException(new IOException("Test history unavailable"));
        await refresh;

        Assert.True(viewModel.CanAct);
        Assert.False(viewModel.IsLoadFailed);
        Assert.False(viewModel.HasMeasure);
    }

    [Fact]
    public async Task ReturningToCoursesWithoutVisibleProgressChangesKeepsTheListInPlace()
    {
        var reading = new Mock<IReadingService>();
        Course course = ArticleContent.Courses(AppStrings.Language)[0];
        DateTime now = new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);
        ReadingState state = new() { Courses = [new(course.Id, now, [new(1, now, null)])] };
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => state);
        var viewModel = new CoursesViewModel(new TestNavigationService(Mock.Of<INavigation>()), reading.Object, ReadyDatabase());
        await viewModel.RefreshAsync();
        var visibleSections = viewModel.Sections;

        state = new ReadingState
        {
            LastArticleId = ArticleIds.Sleep,
            Courses = [new(course.Id, now, [new(1, now, "Updated reflection")])]
        };
        viewModel.RefreshAdEligibility();
        await viewModel.RefreshAsync();

        Assert.Same(visibleSections, viewModel.Sections);
        Assert.Equal(AppStrings.CourseProgress(1, course.Days.Count), viewModel.Sections[0][0].MetaText);

        state = new ReadingState { Courses = [new(course.Id, now, [new(1, now, null)], now)] };
        await viewModel.RefreshAsync();

        Assert.Equal(AppStrings.CourseFinished, viewModel.Sections[0][0].MetaText);
        Assert.True(viewModel.Sections[0][0].IsRead);

        state = new ReadingState();
        await viewModel.RefreshAsync();

        Assert.False(viewModel.Sections[0][0].IsRead);
        Assert.Equal(AppStrings.ArticlesCourseMeta(course.Days.Count, course.Days.Max(day => day.Minutes)),
            viewModel.Sections[0][0].MetaText);
    }

    [Fact]
    public async Task FailedBookmarkReadDoesNotLookLikeAnEmptySavedList()
    {
        var reading = new Mock<IReadingService>();
        reading.SetupSequence(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Bookmarks unavailable"))
            .ReturnsAsync(new ReadingState { Saved = [ArticleIds.Sleep] });
        var viewModel = new ArticlesViewModel(new TestNavigationService(Mock.Of<INavigation>()), reading.Object, ReadyDatabase(), Mock.Of<IUiHaptics>());
        viewModel.SelectFilterCommand.Execute("saved");
        Assert.True(viewModel.ShowSavedLoading);
        Assert.False(viewModel.HasEmptyText);

        await viewModel.RefreshAsync();
        Assert.True(viewModel.ShowSavedLoadFailure);
        Assert.False(viewModel.HasEmptyText);

        await viewModel.RefreshAsync();
        Assert.False(viewModel.ShowSavedLoadFailure);
        Assert.Single(Assert.Single(viewModel.Sections));
    }

    [Fact]
    public async Task RetryInSavedArticlesRestartsDatabaseInitialization()
    {
        var database = new DatabaseReadySignal();
        Task retry = database.SignalFailureAndWaitForRetryAsync(new IOException("Database unavailable"));
        var reading = new Mock<IReadingService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadingState { Saved = [ArticleIds.Sleep] });
        var viewModel = new ArticlesViewModel(new TestNavigationService(Mock.Of<INavigation>()), reading.Object, database, Mock.Of<IUiHaptics>());
        viewModel.SelectFilterCommand.Execute("saved");
        await viewModel.RefreshAsync();
        Assert.True(viewModel.ShowSavedLoadFailure);

        viewModel.RetrySavedCommand.Execute(null);
        await retry.WaitAsync(TimeSpan.FromSeconds(2));
        database.SignalReady();

        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.Sections.Count == 1);
        Assert.Single(viewModel.Sections[0]);
        Assert.False(viewModel.ShowSavedLoadFailure);
    }

    [Fact]
    public void ReselectingAnArticleFilterKeepsItsListInPlace()
    {
        var viewModel = new ArticlesViewModel(new TestNavigationService(Mock.Of<INavigation>()),
            Mock.Of<IReadingService>(), ReadyDatabase(), Mock.Of<IUiHaptics>());
        var allSections = viewModel.Sections;

        viewModel.SelectFilterCommand.Execute(viewModel.Filters[0].Key);

        Assert.Same(allSections, viewModel.Sections);

        viewModel.SelectFilterCommand.Execute(viewModel.Filters[2].Key);
        var topicSections = viewModel.Sections;
        Assert.NotSame(allSections, topicSections);
        Assert.Equal(viewModel.Filters[2].Title, Assert.Single(topicSections).Title);

        viewModel.SelectFilterCommand.Execute(viewModel.Filters[2].Key);

        Assert.Same(topicSections, viewModel.Sections);
    }

    [Fact]
    public async Task AFailedReadMarkRemainsUnsavedUntilTheReaderSuccessfullyRetries()
    {
        var reading = new Mock<IReadingService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ReadingState());
        reading.SetupSequence(service => service.MarkReadAsync(ArticleIds.Sleep, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Reading progress unavailable"))
            .Returns(Task.CompletedTask);
        var viewModel = new ArticleReaderViewModel(new TestNavigationService(Mock.Of<INavigation>()),
            reading.Object, ReadyDatabase(), ArticleIds.Sleep, Mock.Of<IUiHaptics>(), Mock.Of<IReadAloudSpeech>());

        await viewModel.ReachedEndAsync();

        Assert.False(viewModel.IsRead);
        Assert.True(viewModel.ShowReadSaveFailure);
        await viewModel.ReachedEndAsync();
        reading.Verify(service => service.MarkReadAsync(ArticleIds.Sleep, It.IsAny<CancellationToken>()), Times.Once);

        await ViewModels.VmTestHelpers.RunAsync(viewModel.RetryReadSaveCommand);

        Assert.True(viewModel.IsRead);
        Assert.False(viewModel.ShowReadSaveFailure);
        reading.Verify(service => service.MarkReadAsync(ArticleIds.Sleep, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CancellingTheExitFromACourseDayKeepsTheUnsavedNote()
    {
        var navigation = new Mock<INavigationService>();
        var reading = new Mock<IReadingService>();
        var dialogs = new Mock<IDialogService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ReadingState());
        reading.Setup(service => service.StateOf(1, null)).Returns(CourseDayState.Open);
        dialogs.SetupSequence(service => service.AskSheetAsync(AppStrings.CourseDiscardReflectionTitle,
                AppStrings.CourseDiscardReflectionBody, AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, true))
            .ReturnsAsync(false)
            .ReturnsAsync(true);
        string courseId = ArticleContent.Courses(AppStrings.Language)[0].Id;
        var viewModel = new CourseDayViewModel(navigation.Object, reading.Object, dialogs.Object, ReadyDatabase(),
            courseId, 1, Mock.Of<IUiHaptics>(), Mock.Of<IReadAloudSpeech>());
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.CanWrite);
        viewModel.Reflection = "My note";

        await ViewModels.VmTestHelpers.RunAsync(viewModel.BackCommand);

        Assert.Equal("My note", viewModel.Reflection);
        navigation.Verify(service => service.GoBackAsync(), Times.Never);

        await ViewModels.VmTestHelpers.RunAsync(viewModel.BackCommand);

        navigation.Verify(service => service.GoBackAsync(), Times.Once);
    }

    [Fact]
    public async Task Refreshing_a_course_day_after_midnight_unlocks_the_editor()
    {
        var reading = new Mock<IReadingService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ReadingState());
        reading.SetupSequence(service => service.StateOf(2, null))
            .Returns(CourseDayState.Tomorrow)
            .Returns(CourseDayState.Open);
        string courseId = ArticleContent.Courses(AppStrings.Language)[0].Id;
        var viewModel = new CourseDayViewModel(Mock.Of<INavigationService>(), reading.Object,
            Mock.Of<IDialogService>(), ReadyDatabase(), courseId, 2, Mock.Of<IUiHaptics>(), Mock.Of<IReadAloudSpeech>());
        Assert.False(viewModel.CanWrite);

        await viewModel.RefreshStateAsync();

        Assert.True(viewModel.CanWrite);
        Assert.True(viewModel.CanComplete);
    }

    [Fact]
    public async Task CourseReflectionIsReadOnlyWhileCompletionIsSaving()
    {
        var reading = new Mock<IReadingService>();
        reading.Setup(service => service.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ReadingState());
        reading.Setup(service => service.StateOf(1, null)).Returns(CourseDayState.Open);
        string courseId = ArticleContent.Courses(AppStrings.Language)[0].Id;
        var save = new TaskCompletionSource<CourseDayOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        reading.Setup(service => service.CompleteDayAsync(courseId, 1, "My note", It.IsAny<CancellationToken>()))
            .Returns(save.Task);
        var viewModel = new CourseDayViewModel(Mock.Of<INavigationService>(), reading.Object,
            Mock.Of<IDialogService>(), ReadyDatabase(), courseId, 1, Mock.Of<IUiHaptics>(), Mock.Of<IReadAloudSpeech>());
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.CanWrite);
        viewModel.Reflection = "My note";

        viewModel.CompleteCommand.Execute(null);

        Assert.False(viewModel.CanWrite);
        save.SetResult(CourseDayOutcome.NotOpen);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.CanWrite);
        Assert.Equal("My note", viewModel.Reflection);
    }

    private static DatabaseReadySignal ReadyDatabase()
    {
        DatabaseReadySignal ready = new();
        ready.SignalReady();
        return ready;
    }
}
