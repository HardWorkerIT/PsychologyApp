using Moq;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Application.Abstractions.Persistence;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Exposure;
using PsychologyApp.Domain.Exposure;
using PsychologyApp.Presentation.Pages.ClinicalCare.Exposure;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

public sealed class ExposureViewModelTests
{
    private readonly Mock<INavigationService> _navigation = new();

    [Fact]
    public async Task ExpiredScreeningReturnsToUnansweredQuestionsWhenStartingATask()
    {
        Mock<IExposureService> service = new();
        service.Setup(s => s.GetPlanAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ExposurePlan
        {
            Screening = ExposureScreeningResult.Allowed,
            ScreenedAt = DateTime.UtcNow,
            Steps = [new ExposureStep("step", "Practice step", 30)]
        });
        service.Setup(s => s.StartTaskAsync("step", It.IsAny<string>(), It.IsAny<int>(),
                It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExposureScreeningRequiredException());
        ExposureViewModel viewModel = new(_navigation.Object, service.Object, Mock.Of<IUiHaptics>());
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsHome);
        foreach (ExposureQuestionItem question in viewModel.Questions)
        {
            question.Answer = false;
        }

        viewModel.StartTaskCommand.Execute(null);
        await VmTestHelpers.RunAsync(viewModel.GoCommand);

        Assert.True(viewModel.IsScreening);
        Assert.False(viewModel.CanScreen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CrisisScreeningOpensHelpWhenPlanStorageIsUnavailable(bool screeningWriteFails)
    {
        Mock<IExposureService> service = new();
        service.SetupSequence(s => s.GetPlanAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExposurePlan?)null)
            .ThrowsAsync(new IOException("Could not read the saved plan."));
        var screen = service.Setup(s => s.ScreenAsync(It.IsAny<ExposureScreeningAnswers>(), It.IsAny<CancellationToken>()));
        if (screeningWriteFails)
        {
            screen.ThrowsAsync(new IOException("Could not save the screening."));
        }
        else
        {
            screen.ReturnsAsync(ExposureScreeningResult.Crisis);
        }

        ExposureViewModel viewModel = new(_navigation.Object, service.Object, Mock.Of<IUiHaptics>());
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsScreening);
        foreach (ExposureQuestionItem question in viewModel.Questions)
        {
            question.Answer = false;
        }
        viewModel.Questions[0].Answer = true;

        await VmTestHelpers.RunAsync(viewModel.ScreenCommand);

        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
        Assert.False(viewModel.IsHome);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PendingTaskCanBeReportedAfterRemovingItsStep(bool hasOtherStep)
    {
        var service = new Mock<IExposureService>();
        DateTime now = DateTime.UtcNow;
        service.Setup(s => s.GetPlanAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ExposurePlan
        {
            Screening = ExposureScreeningResult.Allowed,
            ScreenedAt = now,
            Steps = hasOtherStep ? [new ExposureStep("other", "Another step", 30)] : [],
            Sessions = [new ExposureSession { Id = "session", StepId = "removed", CreatedAt = now }]
        });
        ExposureViewModel viewModel = new(_navigation.Object, service.Object, Mock.Of<IUiHaptics>());
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsHome);

        Assert.True(viewModel.HasPending);
        Assert.False(viewModel.HasCurrentStep);
        viewModel.ReportCommand.Execute(null);
        Assert.True(viewModel.IsAfter);
    }

    [Fact]
    public async Task ACrisisReportStillOpensHelpWhenItsWriteFails()
    {
        DateTime now = DateTime.UtcNow;
        ExposurePlan savedPlan = new()
        {
            Screening = ExposureScreeningResult.Allowed,
            ScreenedAt = now,
            Steps = [new ExposureStep("step", "Practice step", 30)],
            Sessions = [new ExposureSession { Id = "session", StepId = "step", CreatedAt = now }]
        };
        Mock<IExposureRepository> repository = new();
        repository.Setup(r => r.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(savedPlan);
        repository.Setup(r => r.SaveAsync(It.IsAny<ExposurePlan>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Could not save the report."));
        ICrisisDetector detector = Mock.Of<ICrisisDetector>(d => d.IsCrisis("crisis signal"));
        ExposureService service = new(repository.Object, detector);
        ExposureViewModel viewModel = new(_navigation.Object, service, Mock.Of<IUiHaptics>());
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsHome);

        viewModel.ReportCommand.Execute(null);
        viewModel.WhatHappened = "crisis signal";
        viewModel.Outcomes[0].SelectCommand.Execute(null);
        viewModel.SafetyAnswerCommand.Execute("no");
        await VmTestHelpers.RunAsync(viewModel.SaveReportCommand);

        _navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
        Assert.True(viewModel.IsAfter);
        Assert.Equal("crisis signal", viewModel.WhatHappened);
    }
}
