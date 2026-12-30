using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession.SubViewModels.Polarity;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession.SubViewModels.PaperList;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

[Collection("Localization")]
public sealed class PracticeSessionViewModelTests
{
    public PracticeSessionViewModelTests()
    {
        AppStrings.LanguageOverride = UserPreferences.DefaultLanguage;
    }

    [Fact]
    public void PolarityViewModel_Add_AddsItemAndClearsFields()
    {
        PolarityViewModel viewModel = CreatePolarityViewModel();

        viewModel.Positive = "Calm";
        viewModel.Negative = "Anxiety";
        viewModel.Add.Execute(null);

        Assert.Single(viewModel.polarities);
        Assert.Equal(string.Empty, viewModel.Positive);
        Assert.Equal(string.Empty, viewModel.Negative);
        Assert.True(viewModel.IsFull);
    }

    [Fact]
    public void PaperListViewModel_Add_AddsPaperAndClearsTextWhenConfigured()
    {
        Mock<IUiHaptics> haptics = new();
        PaperListViewModel viewModel = CreatePaperListViewModel(clearTextAfterAdd: true, haptics.Object);

        viewModel.Text = "Worry thought";
        viewModel.AddCommand.Execute(null);

        Assert.Single(viewModel.PapersObservableCollection);
        haptics.Verify(feedback => feedback.EntryAdded(), Times.Once);
        Assert.Equal(string.Empty, viewModel.Text);
        Assert.True(viewModel.IsFull);
    }

    [Fact]
    public async Task OpeningAnEntryPracticeLoadsItsSavedDraft()
    {
        TaskCompletionSource draftLoadStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string key, CancellationToken _) =>
            {
                draftLoadStarted.TrySetResult();
                return Task.FromResult<string?>(null);
            });
        EntryDraftCoordinator draftCoordinator = new(NullLogger<EntryDraftCoordinator>.Instance);
        ListTechniqueSessionHelper sessionHelper = CreateSessionHelper(progress.Object);

        TechniqueSessionViewModel viewModel = new(
            TechniqueId.Spin,
            CreateNavigationService(),
            progress.Object,
            sessionHelper,
            draftCoordinator,
            Catalog(), Mock.Of<IUiHaptics>());

        await viewModel.InitializeTechniqueAsync(TechniqueId.Spin);
        await draftLoadStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

        progress.Verify(
            p => p.GetSessionDraftAsync(nameof(TechniqueId.Spin), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ReopeningAPracticeResumesAfterAnIntentionallySkippedStep()
    {
        string? savedDraft = null;
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetSessionDraftAsync(nameof(TechniqueId.ThoughtRecord), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(savedDraft));
        progress.Setup(p => p.SaveSessionDraftAsync(nameof(TechniqueId.ThoughtRecord), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string payload, CancellationToken _) => savedDraft = payload)
            .Returns(Task.CompletedTask);
        EntryDraftCoordinator originalDraft = new(NullLogger<EntryDraftCoordinator>.Instance);
        TechniqueSessionViewModel original = await OpenAsync(originalDraft);

        original.NextStepCommand.Execute(null);
        await originalDraft.SaveAsync();
        TechniqueSessionViewModel reopened = await OpenAsync(new EntryDraftCoordinator(NullLogger<EntryDraftCoordinator>.Instance));

        Assert.Equal(1, reopened.CurrentStepIndex);
        Assert.All(reopened.Entries, entry => Assert.True(string.IsNullOrEmpty(entry.Text)));

        async Task<TechniqueSessionViewModel> OpenAsync(EntryDraftCoordinator coordinator)
        {
            TechniqueSessionViewModel viewModel = new(
                TechniqueId.ThoughtRecord, CreateNavigationService(), progress.Object, CreateSessionHelper(progress.Object), coordinator, Catalog(), Mock.Of<IUiHaptics>());
            await viewModel.InitializeTechniqueAsync(TechniqueId.ThoughtRecord);
            await viewModel.WaitForDraftLoadAsync();
            return viewModel;
        }
    }

    [Theory]
    [InlineData(TechniqueId.Breathing)]
    [InlineData(TechniqueId.Balloons)]
    [InlineData(TechniqueId.BusyMind)]
    [InlineData(TechniqueId.CyclicSigh)]
    [InlineData(TechniqueId.MuscleRelax)]
    [InlineData(TechniqueId.SensoryComfort)]
    [InlineData(TechniqueId.UrgeSurfing)]
    public async Task ShortPracticeStartsWithTheExerciseAndOffersTheRatingAfterward(TechniqueId techniqueId)
    {
        TechniqueSessionViewModel session = await OpenPracticeAsync(techniqueId, savedDraft: null);

        Assert.False(session.AsksPreIntensity);
        Assert.False(session.CanGoToPreviousStep);
        Assert.Equal(0.5d, session.StepProgress);
        Assert.Equal(AppStrings.TechniqueContinueBadge, session.NextStepText);
        Assert.Same(session.Entries[1], session.CurrentEntry);

        session.NextStepCommand.Execute(null);

        Assert.Same(session.Entries[2], session.CurrentEntry);
        Assert.True(session.CanFinish);
        Assert.True(string.IsNullOrEmpty(session.Entries[0].Text));
    }

    [Theory]
    [InlineData(TechniqueId.ExternalOrientation)]
    [InlineData(TechniqueId.PauseBeforeReaction)]
    public async Task PracticeCanContinueWithoutRecordingTheFirstObservations(TechniqueId techniqueId)
    {
        TechniqueSessionViewModel session = await OpenPracticeAsync(techniqueId, savedDraft: null);

        Assert.Equal(AppStrings.TechniqueContinueBadge, session.NextStepText);
        Assert.Equal(0, session.CurrentStepIndex);
        session.NextStepCommand.Execute(null);
        Assert.Equal(1, session.CurrentStepIndex);
        Assert.All(session.Entries, entry => Assert.True(string.IsNullOrEmpty(entry.Text)));
    }

    [Theory]
    [InlineData(TechniqueId.BodyScan, false)]
    [InlineData(TechniqueId.Flashback, true)]
    public async Task ObservationPracticeStartsWithObservationAndCanContinueWithoutWriting(
        TechniqueId techniqueId, bool secondStepIsAlsoAnExercise)
    {
        TechniqueSessionViewModel session = await OpenPracticeAsync(techniqueId, savedDraft: null);

        Assert.Same(session.Entries[1], session.CurrentEntry);
        Assert.False(session.CanGoToPreviousStep);
        Assert.Equal(AppStrings.TechniqueContinueBadge, session.NextStepText);

        session.NextStepCommand.Execute(null);

        Assert.Same(session.Entries[2], session.CurrentEntry);
        Assert.Equal(secondStepIsAlsoAnExercise ? AppStrings.TechniqueContinueBadge : AppStrings.TechniqueStepSkip, session.NextStepText);
        Assert.All(session.Entries, entry => Assert.True(string.IsNullOrEmpty(entry.Text)));
    }

    [Theory]
    [InlineData(TechniqueId.Breathing)]
    [InlineData(TechniqueId.UrgeSurfing)]
    [InlineData(TechniqueId.BodyScan)]
    [InlineData(TechniqueId.Flashback)]
    public async Task AnExistingDraftKeepsItsBaselineAndItsPlace(TechniqueId techniqueId)
    {
        TechniqueSessionViewModel session = await OpenPracticeAsync(
            techniqueId, """{"Fields":{"0":"7"},"StepIndex":1}""");

        Assert.Equal("7", session.Entries[0].Text);
        Assert.Same(session.Entries[1], session.CurrentEntry);
        Assert.True(session.CanGoToPreviousStep);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("""{"Fields":{"0":"Existing draft"},"StepIndex":1}""", "Existing draft")]
    public async Task ChatSituationIsOptionalAndDoesNotOverwriteDraft(string? draft, string expected)
    {
        TestNavigationService navigation = new(Mock.Of<INavigation>()) { ChatPracticeSituation = "A work meeting" };
        TechniqueSessionViewModel session = await OpenPracticeAsync(TechniqueId.ThoughtRecord, draft, navigation);
        Assert.Equal("A work meeting", session.Entries[0].RecentText);
        Assert.Equal(expected, session.Entries[0].Text);
        Assert.DoesNotContain(session.Entries.Skip(1), item => item.RecentText == "A work meeting");
    }

    private static async Task<TechniqueSessionViewModel> OpenPracticeAsync(TechniqueId techniqueId, string? savedDraft,
        TestNavigationService? navigation = null)
    {
        Mock<IUserProgressService> progress = new();
        progress.Setup(p => p.GetSessionDraftAsync(techniqueId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedDraft);
        EntryDraftCoordinator coordinator = new(NullLogger<EntryDraftCoordinator>.Instance);
        TechniqueSessionViewModel session = new(
            techniqueId, navigation ?? CreateNavigationService(), progress.Object, CreateSessionHelper(progress.Object),
            coordinator, Catalog(), Mock.Of<IUiHaptics>());
        await session.InitializeTechniqueAsync(techniqueId);
        await session.WaitForDraftLoadAsync();
        return session;
    }

    [Fact]
    public async Task TechniqueSessionViewModel_MarkSessionCompleted_StopsDraftSave()
    {
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        EntryDraftCoordinator draftCoordinator = new(NullLogger<EntryDraftCoordinator>.Instance);
        ListTechniqueSessionHelper sessionHelper = CreateSessionHelper(progress.Object);

        TechniqueSessionViewModel viewModel = new(
            TechniqueId.Spin,
            CreateNavigationService(),
            progress.Object,
            sessionHelper,
            draftCoordinator,
            Catalog(), Mock.Of<IUiHaptics>());

        await draftCoordinator.MarkSessionCompletedAsync();
        viewModel.SaveEntryDraftIfNeeded();

        progress.Verify(
            p => p.SaveSessionDraftAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static PolarityViewModel CreatePolarityViewModel()
    {
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        PolarityListDraftCoordinator coordinator = new(NullLogger<PolarityListDraftCoordinator>.Instance);
        coordinator.Attach(TechniqueId.Polarity.ToString(), progress.Object);

        return new PolarityViewModel(
            CreateNavigationService(),
            progress.Object,
            CreateSessionHelper(progress.Object),
            coordinator,
            Catalog(), Mock.Of<IUiHaptics>());
    }

    private static PaperListViewModel CreatePaperListViewModel(bool clearTextAfterAdd, IUiHaptics haptics)
    {
        Mock<IUserProgressService> progress = new();
        progress
            .Setup(p => p.GetSessionDraftAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        PaperListDraftCoordinator coordinator = new(NullLogger<PaperListDraftCoordinator>.Instance);
        coordinator.Attach(TechniqueId.Paper.ToString(), progress.Object);

        return new PaperListViewModel(
            CreateNavigationService(),
            TechniqueId.Paper,
            clearTextAfterAdd,
            progress.Object,
            CreateSessionHelper(progress.Object),
            coordinator,
            Catalog(), haptics);
    }

    private static ITechniqueCatalogService Catalog() =>
        new TechniqueCatalogService(new BuiltInTechniqueCatalogProvider(() => "ru"));

    private static TestNavigationService CreateNavigationService()
    {
        Mock<INavigation> navigation = new();
        return new TestNavigationService(navigation.Object);
    }

    private static ListTechniqueSessionHelper CreateSessionHelper(IUserProgressService progress)
    {
        Mock<INavigationService> navigation = new();
        return new ListTechniqueSessionHelper(
            new TechniqueSessionCompletionService(Mock.Of<IPracticeReminderCoordinator>(), Mock.Of<PsychologyApp.Application.ClinicalCare.IClinicalCareService>()),
            progress,
            navigation.Object);
    }
}
