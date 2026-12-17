using PsychologyApp.Presentation.Shared.Navigation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Tests;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Pages.RunTests.Question;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using PsychologyApp.Presentation.Shared.UI.Overlays;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

/// <summary>Taking a questionnaire step by step: one question at a time, nothing skipped, one save at the end.</summary>
public sealed class QuestionViewModelTests
{
    private readonly Mock<IToastService> _toasts = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<INavigationService> _navigation = new();
    private readonly Mock<IUserProgressService> _progress = new();
    private readonly Mock<IQuestionnaireScoringService> _scoring = new();
    private readonly Mock<IQuestionnaireResultDetailService> _detail = new();
    private readonly Mock<ITestCatalogService> _catalog = new();
    private readonly Mock<PsychologyApp.Application.ClinicalCare.IClinicalCareService> _care = new();

    private static List<TestQuestion> Questions(int count) =>
        Enumerable.Range(1, count).Select(n => new TestQuestion
        {
            Number = n,
            Context = $"Question {n}",
            Answers = [new Answer { Number = 1, Ball = 0, Text = "never" }, new Answer { Number = 2, Ball = 1, Text = "often" }]
        }).ToList();

    private QuestionViewModel Create(int count = 3, bool single = true, string? testId = "gad7",
        string analyzerId = "gad7", List<TestQuestion>? questions = null)
    {
        _scoring.Setup(s => s.TryValidateAllAnswered(It.IsAny<IEnumerable<TestQuestion>>()))
            .Returns<IEnumerable<TestQuestion>>(qs => qs.All(q => q.Answers.Any(a => a.Selected)));
        _scoring.Setup(s => s.Calculate(It.IsAny<IEnumerable<TestQuestion>>(), "gad7"))
            .Returns(new QuestionnaireScoringResult(7, 1, null, "gad7"));
        _detail.Setup(d => d.BuildAsync(It.IsAny<QuestionnaireDetailBuildRequest>(), It.IsAny<ITestCatalogService>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QuestionnaireResultDetail?)null);
        _progress.Setup(p => p.SaveTestResultAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _navigation.Setup(n => n.GoToTestResultAsync(
                It.IsAny<TestResultInfo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NavigationRunStatus.Completed);
        _navigation.Setup(n => n.GoBackAsync()).Returns(Task.CompletedTask);

        QuestionnaireSubmissionService submission = new(_scoring.Object);
        TestRunCoordinator coordinator = new(submission, new QuestionnaireDetailBuilder(_detail.Object, _catalog.Object), _care.Object);
        return new QuestionViewModel(
            questions ?? Questions(count),
            score => $"score {score}",
            single,
            _toasts.Object,
            _dialogs.Object,
            _navigation.Object,
            _progress.Object,
            submission,
            coordinator,
            _catalog.Object,
            NullLogger<QuestionViewModel>.Instance,
            testId is null ? null : new TestSessionInfo { TestId = testId, AnalyzerId = analyzerId });
    }

    private static void Pick(QuestionViewModel viewModel, int answerIndex) =>
        viewModel.CurrentAnswers[answerIndex].SelectCommand.Execute(null);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TraumaScreenOnlyAsksSymptomQuestionsWhenExposureIsEndorsed(bool exposed)
    {
        List<TestQuestion> questions =
        [
            new TestQuestion
            {
                Number = 0,
                Answers = [new Answer { Number = 1, Ball = 0, Text = "Yes" }, new Answer { Number = 2, Ball = 0, Text = "No" }]
            },
            .. Questions(5)
        ];
        QuestionViewModel viewModel = Create(testId: "pcptsd5", analyzerId: "pcptsd5", questions: questions);
        _scoring.Setup(s => s.Calculate(It.Is<IEnumerable<TestQuestion>>(qs => qs.Count() == 1), TestIds.PcPtsd5NotAdministered))
            .Returns(new QuestionnaireScoringResult(0, -1, null, TestIds.PcPtsd5NotAdministered));

        Pick(viewModel, exposed ? 0 : 1);
        Assert.Equal(!exposed, viewModel.IsLastStep);
        if (exposed)
        {
            await VmTestHelpers.WaitUntilAsync(() => viewModel.CurrentIndex == 1);
            _progress.Verify(p => p.SaveTestResultAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        else
        {
            await VmTestHelpers.RunAsync(viewModel.NextCommand);
            Assert.Equal(0, viewModel.CurrentIndex);
            _progress.Verify(p => p.SaveTestResultAsync("pcptsd5", 0, It.IsAny<string>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
            _navigation.Verify(n => n.GoToTestResultAsync(
                It.Is<TestResultInfo>(result => result.AnalyzerId == TestIds.PcPtsd5NotAdministered
                    && result.Interpretation == AppStrings.PcPtsd5NotAdministered && result.RecommendedTechnique == null),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public void TheFirstQuestionIsShownWithItsAnswersAndNoBackButton()
    {
        QuestionViewModel viewModel = Create(3);

        Assert.Equal(1, viewModel.CurrentQuestionNumber);
        Assert.Equal("Question 1", viewModel.CurrentQuestionContext);
        Assert.Equal(["never", "often"], viewModel.CurrentAnswers.Select(a => a.Text));
        Assert.True(viewModel.IsFirstStep);
        Assert.False(viewModel.IsPreviousVisible);
        Assert.False(viewModel.IsLastStep);
        Assert.False(viewModel.CanAdvance);
        Assert.Equal(3, viewModel.TotalCount);
    }

    [Fact]
    public async Task NextIsRefusedUntilTheCurrentQuestionIsAnsweredAndTheHintShows()
    {
        QuestionViewModel viewModel = Create(3);
        bool hinted = false;
        viewModel.ValidationHintRequested += (_, _) => hinted = true;

        Assert.False(viewModel.NextCommand.CanExecute(null));
        viewModel.NextCommand.Execute(null);
        await VmTestHelpers.WaitUntilAsync(() => hinted);

        Assert.Equal(0, viewModel.CurrentIndex);
        Assert.True(hinted);

        Pick(viewModel, 0);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CanAdvance);
        Assert.True(viewModel.CanAdvance);
    }

    [Fact]
    public async Task ASingleAnswerSelectsOnlyThatAnswer()
    {
        QuestionViewModel viewModel = Create(3);

        Pick(viewModel, 0);
        await Task.Delay(20);
        viewModel.CurrentAnswers[1].SelectCommand.Execute(null);

        Assert.False(viewModel.CurrentAnswers[0].IsSelected);
        Assert.True(viewModel.CurrentAnswers[1].IsSelected);
        Assert.Equal([2], viewModel.CurrentQuestion!.Answers.Where(a => a.Selected).Select(a => a.Number));
    }

    [Fact]
    public async Task ASingleAnswerMovesOnToTheNextQuestionByItself()
    {
        QuestionViewModel viewModel = Create(3);

        Pick(viewModel, 1);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CurrentIndex == 1, 3000);

        Assert.Equal(2, viewModel.CurrentQuestionNumber);
        Assert.True(viewModel.IsPreviousVisible);
        Assert.False(viewModel.CanAdvance);
    }

    [Fact]
    public async Task TheLastQuestionDoesNotAdvanceByItselfAndFinishSavesOnceAndOpensTheResult()
    {
        QuestionViewModel viewModel = Create(1);

        Pick(viewModel, 0);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsLastStep);
        Assert.True(viewModel.IsLastStep);
        _progress.Verify(p => p.SaveTestResultAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);

        await VmTestHelpers.RunAsync(viewModel.NextCommand);
        await VmTestHelpers.RunAsync(viewModel.NextCommand);

        _progress.Verify(p => p.SaveTestResultAsync("gad7", 7, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        _navigation.Verify(n => n.GoToTestResultAsync(
            It.Is<TestResultInfo>(result => result.Score == 7 && result.TestId == "gad7" && result.AnalyzerId == "gad7"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AGuidanceScreenNavigationFailureDoesNotMakeFinishSaveTheResultAgain()
    {
        QuestionViewModel viewModel = Create(1);
        _scoring.Setup(s => s.Calculate(It.IsAny<IEnumerable<TestQuestion>>(), "gad7"))
            .Returns(new QuestionnaireScoringResult(7, 1, null, "gad7", true));
        _navigation.SetupSequence(n => n.GoToCrisisHubAsync())
            .ThrowsAsync(new InvalidOperationException("Navigation unavailable"))
            .Returns(Task.CompletedTask);
        Pick(viewModel, 1);

        await VmTestHelpers.RunAsync(viewModel.NextCommand);
        Assert.True(viewModel.ResultNavigationFailed);
        Assert.False(viewModel.CanEditAnswers);
        Pick(viewModel, 0);
        Assert.True(viewModel.CurrentAnswers[1].IsSelected);
        Assert.Equal(AppStrings.TestsOpenSavedResult, viewModel.NextButtonText);
        await VmTestHelpers.RunAsync(viewModel.NextCommand);
        Assert.False(viewModel.ResultNavigationFailed);

        _progress.Verify(p => p.SaveTestResultAsync("gad7", 7, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Exactly(2));
        _toasts.Verify(t => t.LongToast(AppStrings.TestsResultNavigationFailedMessage, AppToastKind.Info), Times.Once);
    }

    [Fact]
    public async Task ThePracticeTheScoreRecommendsIsOfferedOnTheResultPage()
    {
        QuestionViewModel viewModel = Create(1);
        _scoring.Setup(s => s.Calculate(It.IsAny<IEnumerable<TestQuestion>>(), "gad7"))
            .Returns(new QuestionnaireScoringResult(7, 1, TechniqueId.Spin, "gad7"));

        Pick(viewModel, 0);
        await VmTestHelpers.RunAsync(viewModel.NextCommand);

        _navigation.Verify(n => n.GoToTestResultAsync(
            It.Is<TestResultInfo>(result => result.Score == 7 && result.RecommendedTechnique == TechniqueId.Spin
                && result.TestId == "gad7" && result.AnalyzerId == "gad7"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AMultipleChoiceQuestionAllowsSeveralAnswersAndNeverAdvancesByItself()
    {
        QuestionViewModel viewModel = Create(2, single: false);

        Pick(viewModel, 0);
        await Task.Delay(20);
        viewModel.CurrentAnswers[1].SelectCommand.Execute(null);
        await Task.Delay(500);

        Assert.True(viewModel.IsMultiChoiceHintVisible);
        Assert.Equal(2, viewModel.CurrentQuestion!.Answers.Count(a => a.Selected));
        Assert.Equal(0, viewModel.CurrentIndex);

        viewModel.CurrentAnswers[0].SelectCommand.Execute(null);
        await Task.Delay(500);
        Assert.Equal([2], viewModel.CurrentQuestion.Answers.Where(a => a.Selected).Select(a => a.Number));
    }

    [Fact]
    public async Task GoingBackKeepsTheAnswersAndTheFirstStepLeavesTheTest()
    {
        QuestionViewModel viewModel = Create(3);
        Pick(viewModel, 1);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CurrentIndex == 1, 3000);

        await VmTestHelpers.RunAsync(viewModel.PreviousCommand);

        Assert.Equal(0, viewModel.CurrentIndex);
        Assert.True(viewModel.CurrentAnswers[1].IsSelected);

        _dialogs.Setup(dialogs => dialogs.AskSheetAsync(AppStrings.UnsavedExitTitle, AppStrings.TestsDiscardAnswers,
            AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, true)).ReturnsAsync(true);
        await VmTestHelpers.RunAsync(viewModel.PreviousCommand);
        _navigation.Verify(n => n.GoBackAsync(), Times.Once);
    }

    [Fact]
    public async Task CancellingExitKeepsTheAnswersInTheQuestionnaire()
    {
        QuestionViewModel viewModel = Create(1);
        _dialogs.Setup(dialogs => dialogs.AskSheetAsync(AppStrings.UnsavedExitTitle, AppStrings.TestsDiscardAnswers,
            AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, true)).ReturnsAsync(false);
        Pick(viewModel, 1);

        await VmTestHelpers.RunAsync(viewModel.BackCommand);

        Assert.True(viewModel.CurrentAnswers[1].IsSelected);
        _navigation.Verify(n => n.GoBackAsync(), Times.Never);
        _dialogs.Verify(dialogs => dialogs.AskSheetAsync(AppStrings.UnsavedExitTitle, AppStrings.TestsDiscardAnswers,
            AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, true), Times.Once);
    }

    [Fact]
    public async Task ASaveThatFailsIsReportedAndCanBeRetried()
    {
        QuestionViewModel viewModel = Create(1);
        _progress.SetupSequence(p => p.SaveTestResultAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"))
            .Returns(Task.CompletedTask);
        Pick(viewModel, 0);
        await Task.Delay(50);

        await VmTestHelpers.RunAsync(viewModel.NextCommand);
        _toasts.Verify(t => t.LongToast(AppStrings.TestsResultSaveFailedMessage, It.IsAny<AppToastKind>()), Times.Once);
        _navigation.Verify(n => n.GoToTestResultAsync(
            It.IsAny<TestResultInfo>(), It.IsAny<CancellationToken>()), Times.Never);

        await VmTestHelpers.RunAsync(viewModel.NextCommand);
        _navigation.Verify(n => n.GoToTestResultAsync(
            It.Is<TestResultInfo>(result => result.Score == 7), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void LongQuestionnairesUseABarAndShortOnesUseSteps()
    {
        Assert.False(Create(5).UseBarProgress);
        Assert.True(Create(9).UseBarProgress);
    }

    [Fact]
    public async Task TheProgressGrowsWithTheStep()
    {
        QuestionViewModel viewModel = Create(4);
        double first = viewModel.Progress;

        Pick(viewModel, 0);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.CurrentIndex == 1, 3000);

        Assert.True(viewModel.Progress > first);
        Assert.Equal(0.5, viewModel.Progress, 3);
    }
}
