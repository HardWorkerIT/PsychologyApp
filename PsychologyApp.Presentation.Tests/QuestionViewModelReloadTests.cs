using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Application.Tests;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Pages.RunTests.Question;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using System.Reflection;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class QuestionViewModelReloadTests
{
    private static readonly QuestionnaireSubmissionService SubmissionService = new(new QuestionnaireScoringService());
    private static readonly Mock<ITestCatalogService> CatalogService = new();
    private static readonly QuestionnaireDetailBuilder DetailBuilder =
        new(new QuestionnaireResultDetailService(), CatalogService.Object);
    private static readonly TestRunCoordinator RunCoordinator =
        new(SubmissionService, DetailBuilder, Mock.Of<PsychologyApp.Application.ClinicalCare.IClinicalCareService>());
    private static readonly ILogger<QuestionViewModel> Logger = NullLogger<QuestionViewModel>.Instance;

    [Fact]
    public async Task RefreshLocalizedProperties_ReloadsQuestionsFromCatalog()
    {
        Mock<ITestCatalogService> catalogService = new();
        catalogService
            .Setup(service => service.GetByIdAsync("beck", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Definition("English question"));

        QuestionViewModel viewModel = CreateViewModel(catalogService.Object);
        typeof(QuestionViewModel).GetMethod("RefreshLocalizedProperties", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(viewModel, null);
        await ViewModels.VmTestHelpers.WaitUntilAsync(() => viewModel.Questions[0].Context == "English question");

        Assert.Equal("English question", viewModel.Questions[0].Context);
        Assert.True(viewModel.Questions[0].Answers[0].Selected);
    }

    [Fact]
    public async Task An_older_reload_cannot_replace_the_latest_questions_or_the_current_answer()
    {
        TaskCompletionSource<TestDefinition?> older = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<ITestCatalogService> catalogService = new();
        catalogService.SetupSequence(service => service.GetByIdAsync("beck", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Definition("Initial questionnaire metadata"))
            .Returns(older.Task)
            .ReturnsAsync(Definition("Latest question"));
        QuestionViewModel viewModel = CreateViewModel(catalogService.Object);

        Task olderReload = ReloadAsync(viewModel);
        await ReloadAsync(viewModel);
        viewModel.Questions[0].Answers[0].Selected = false;
        older.SetResult(Definition("Outdated question"));
        await olderReload;

        Assert.Equal("Latest question", viewModel.Questions[0].Context);
        Assert.False(viewModel.Questions[0].Answers[0].Selected);
    }

    private static TestDefinition Definition(string context) => new()
    {
        TestId = "beck",
        Title = "Beck",
        Subtitle = "Subtitle",
        Description = "Description",
        Comment = "Comment",
        Algorithm = [],
        Kind = TestKind.Questionnaire,
        Questions =
        [
            new Question
            {
                Number = 1,
                Context = context,
                Answers = [new Answer { Number = 1, Ball = 1, Text = "Yes" }]
            }
        ]
    };

    private static QuestionViewModel CreateViewModel(ITestCatalogService catalogService)
    {
        List<Question> questions =
        [
            new()
            {
                Number = 1,
                Context = "Russian question",
                Answers = [new Answer { Number = 1, Ball = 1, Text = "Да", Selected = true }]
            }
        ];

        return new(
            questions,
            score => $"Score {score}",
            singleAnswer: true,
            Mock.Of<IToastService>(),
            Mock.Of<IDialogService>(),
            new TestNavigationService(Mock.Of<INavigation>()),
            Mock.Of<IUserProgressService>(),
            SubmissionService,
            RunCoordinator,
            catalogService,
            Logger,
            new TestSessionInfo { TestId = "beck", AnalyzerId = "beck" });
    }

    private static Task ReloadAsync(QuestionViewModel viewModel) =>
        (Task)typeof(QuestionViewModel).GetMethod("ReloadQuestionsAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(viewModel, null)!;
}
