using Moq;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Features.ManageJournal;
using PsychologyApp.Presentation.Pages.ManageJournal.Journal;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using Xunit;

namespace PsychologyApp.Presentation.Tests.ViewModels;

public sealed class JournalViewModelTests
{
    [Fact]
    public void ThoughtRecordFollowUpKeepsTheOriginalAndRetainsTextForRetry()
    {
        int attempts = 0;
        var saved = new SessionResultDTO { SessionResultId = 29, CompletedAt = DateTime.UtcNow, FollowUpEvent = "An earlier reply" };
        var record = new JournalThoughtRecord(saved, new ThoughtRecordReflection("Conversation", "I can ask"),
            _ => { }, (id, eventNote, conclusion) =>
            {
                Assert.Equal(29, id);
                Assert.Equal("A later reply", eventNote);
                Assert.Equal("My conclusion stayed the same", conclusion);
                return Task.FromResult(++attempts > 1);
            }, (_, _) => Task.CompletedTask, _ => Task.CompletedTask);
        record.OpenEditor();
        record.FollowUpEvent = "A later reply";
        record.FollowUpConclusion = "My conclusion stayed the same";

        record.SaveCommand.Execute(null);
        Assert.True(record.SaveFailed);
        Assert.True(record.IsEditing);
        Assert.Equal("A later reply", record.FollowUpEvent);

        record.SaveCommand.Execute(null);
        Assert.False(record.IsEditing);
        record.OpenEditor();
        Assert.Equal("Conversation", record.Situation);
        Assert.Equal("I can ask", record.Conclusion);
        Assert.Equal("My conclusion stayed the same", record.FollowUpConclusion);
    }

    [Fact]
    public void Collapsing_a_follow_up_with_a_draft_blocks_discussion_until_it_is_saved()
    {
        var saved = new SessionResultDTO { SessionResultId = 29, CompletedAt = DateTime.UtcNow, FollowUpEvent = "Earlier" };
        int discussions = 0;
        var record = new JournalThoughtRecord(saved, new ThoughtRecordReflection("Conversation", "I can ask"),
            _ => { }, (_, _, _) => Task.FromResult(true), (_, _) => Task.CompletedTask,
            _ =>
            {
                discussions++;
                return Task.CompletedTask;
            });
        Assert.True(record.CanDiscuss);
        record.OpenEditor();
        record.FollowUpEvent = "Later";
        record.CloseEditor();

        Assert.False(record.CanDiscuss);
        record.DiscussCommand.Execute(null);
        Assert.Equal(0, discussions);
        Assert.Equal("Later", record.FollowUpEvent);

        record.OpenEditor();
        record.SaveCommand.Execute(null);
        Assert.True(record.CanDiscuss);
        record.DiscussCommand.Execute(null);
        Assert.Equal(1, discussions);
    }

    [Fact]
    public async Task ReopeningJournalKeepsThoughtRecordsCollapsedUntilRequested()
    {
        var catalog = new TechniqueCatalogService(new BuiltInTechniqueCatalogProvider(() => "en"));
        await catalog.GetAsync(TechniqueId.ThoughtRecord);
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync(techniqueCatalog: catalog);
        SessionResultDTO saved = new()
        {
            CompletedAt = DateTime.UtcNow.AddDays(-3),
            ItemKey = "ThoughtRecord",
            SavedToJournal = true,
            PayloadJson = """{"Fields":{"0":"Conversation","3":"I can ask what they meant"}}"""
        };
        progress.Setup(p => p.GetJournalThoughtRecordsAsync(It.IsAny<int>(), 0, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { saved });

        await viewModel.ReloadAsync();
        Assert.True(viewModel.HasThoughtRecords);
        Assert.False(viewModel.ThoughtRecordsExpanded);
        Assert.Empty(viewModel.ThoughtRecords);

        viewModel.ToggleThoughtRecordsCommand.Execute(null);

        JournalThoughtRecord record = Assert.Single(viewModel.ThoughtRecords);
        Assert.Equal("Conversation", record.Situation);
        Assert.Equal("I can ask what they meant", record.Conclusion);

        record.OpenCommand.Execute(null);
        record.FollowUpEvent = "Draft before switching tabs";
        await viewModel.ReloadAsync();

        JournalThoughtRecord reopened = Assert.Single(viewModel.ThoughtRecords);
        Assert.True(viewModel.ThoughtRecordsExpanded);
        Assert.True(reopened.IsEditing);
        Assert.Equal("Draft before switching tabs", reopened.FollowUpEvent);
    }

    [Fact]
    public async Task JournalOffersRetryWhenItCannotCheckForSavedThoughtRecords()
    {
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync();
        progress.SetupSequence(p => p.GetJournalThoughtRecordsAsync(1, 0, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Journal storage unavailable"))
            .ReturnsAsync([new SessionResultDTO()]);

        await viewModel.ReloadAsync();

        Assert.True(viewModel.ThoughtRecordsCheckFailed);
        Assert.False(viewModel.HasThoughtRecords);
        await VmTestHelpers.RunAsync(viewModel.RetryThoughtRecordsCheckCommand);

        Assert.False(viewModel.ThoughtRecordsCheckFailed);
        Assert.True(viewModel.HasThoughtRecords);
    }

    [Fact]
    public async Task OpeningATimelineEntryEditsThatEntryEvenWhenTheDayHasOtherCheckIns()
    {
        var context = new JournalEditorContext();
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync(editorContext: context);
        var day = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        progress.Setup(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new() { MoodEntryId = 11, MoodLevel = 2, RecordedAt = day.ToDateTime(new TimeOnly(9, 0)).ToUniversalTime(), Note = "Morning" },
                new() { MoodEntryId = 12, MoodLevel = 4, RecordedAt = day.ToDateTime(new TimeOnly(19, 0)).ToUniversalTime(), Note = "Selected entry" },
                new() { MoodEntryId = 13, MoodLevel = 3, RecordedAt = day.ToDateTime(new TimeOnly(21, 0)).ToUniversalTime(), Note = "Later entry" }
            ]);
        context.PendingTarget = (day, 12);

        await viewModel.ReloadAsync();

        Assert.True(viewModel.IsEveningSelected);
        Assert.Equal("Selected entry", viewModel.JournalNote);
        viewModel.JournalNote = "Edit the selected entry";
        await viewModel.FlushPendingNoteSaveAsync();
        progress.Verify(p => p.UpdateMoodNoteAsync(12, "Edit the selected entry", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AJourneyToUrgentHelpDoesNotWaitForANoteWrite()
    {
        var (viewModel, progress, navigation) = await CreateWithSavedMoodAsync();
        TaskCompletionSource write = new(TaskCreationOptions.RunContinuationsAsynchronously);
        progress.Setup(p => p.UpdateMoodNoteAsync(1, "My note", It.IsAny<CancellationToken>())).Returns(write.Task);
        navigation.Setup(n => n.GoToCrisisHubAsync()).Returns(Task.CompletedTask);
        viewModel.JournalNote = "My note";
        Task flushing = viewModel.FlushPendingNoteSaveAsync();

        try
        {
            await VmTestHelpers.RunAsync(viewModel.OpenLowMoodHelpCommand);

            navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
            Assert.False(flushing.IsCompleted);
        }
        finally
        {
            write.TrySetResult();
            await flushing;
        }
    }

    [Fact]
    public async Task AFailedCrisisNoteWriteStillOffersUrgentHelpAndKeepsTheDraft()
    {
        const string note = "Не хочу жить";
        Mock<IDialogService> dialogs = new();
        dialogs.Setup(d => d.AskAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);
        var (viewModel, progress, navigation) = await CreateWithSavedMoodAsync(dialogs.Object);
        progress.Setup(p => p.UpdateMoodNoteAsync(1, note, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Journal storage unavailable"));

        viewModel.JournalNote = note;
        await Assert.ThrowsAsync<IOException>(() => viewModel.FlushPendingNoteSaveAsync());

        navigation.Verify(n => n.GoToCrisisHubAsync(), Times.Once);
        Assert.False(viewModel.ShowLowMoodPractices);
        Assert.Empty(viewModel.MoodSavedStatus);
        Assert.Equal(note, viewModel.JournalNote);
    }

    [Fact]
    public async Task AFailedNoteWriteDoesNotSaySavedAndCanBeRetriedWithTheSameText()
    {
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync();
        progress.SetupSequence(p => p.UpdateMoodNoteAsync(1, "My note", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Journal storage unavailable"))
            .Returns(Task.CompletedTask);
        Assert.NotEmpty(viewModel.MoodSavedStatus);

        viewModel.JournalNote = "My note";
        Assert.True(viewModel.ShouldFlushBeforeTabSwitch);
        await Assert.ThrowsAsync<IOException>(() => viewModel.FlushPendingNoteSaveAsync());

        Assert.Empty(viewModel.MoodSavedStatus);
        Assert.True(viewModel.MoodSaveFailed);
        Assert.False(viewModel.ShouldFlushBeforeTabSwitch);
        Assert.Equal("My note", viewModel.JournalNote);

        await VmTestHelpers.RunAsync(viewModel.FlushNoteCommand);

        Assert.NotEmpty(viewModel.MoodSavedStatus);
        Assert.False(viewModel.MoodSaveFailed);
        progress.Verify(p => p.UpdateMoodNoteAsync(1, "My note", It.IsAny<CancellationToken>()), Times.Exactly(2));
        progress.Verify(p => p.UpdateMoodEntryAsync(It.IsAny<long>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Returning_after_failed_autosave_keeps_the_draft_and_opens_the_requested_day_after_retry()
    {
        JournalEditorContext editor = new();
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync(editorContext: editor);
        DateOnly target = DateOnly.FromDateTime(DateTime.Today).AddDays(-2);
        progress.SetupSequence(p => p.UpdateMoodNoteAsync(1, "My draft", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Storage unavailable"))
            .Returns(Task.CompletedTask);
        viewModel.JournalNote = "My draft";
        editor.PendingTarget = (target, null);

        await viewModel.ReloadAsync();

        Assert.True(viewModel.MoodSaveFailed);
        Assert.Equal("My draft", viewModel.JournalNote);
        Assert.Equal((target, (long?)null), editor.PendingTarget);

        await VmTestHelpers.RunAsync(viewModel.FlushNoteCommand);
        Assert.Null(editor.PendingTarget);
        Assert.False(viewModel.MoodSaveFailed);
    }

    [Fact]
    public async Task RetryingTheJournalEditorLoadsThePreviouslySelectedDay()
    {
        var (viewModel, progress, _) = await CreateWithSavedMoodAsync();
        DateOnly day = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        progress.SetupSequence(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Journal storage unavailable"))
            .ReturnsAsync(new List<MoodEntryDTO>());

        viewModel.SelectDayCommand.Execute(day);
        await VmTestHelpers.WaitUntilAsync(() => viewModel.IsEditorLoadFailed);
        bool wasMorning = viewModel.IsMorningSelected;

        await VmTestHelpers.RunAsync(viewModel.RetryEditorLoadCommand);

        Assert.True(viewModel.IsEditorReady);
        Assert.Equal(AppStrings.JournalEditorDayTitle(day), viewModel.DayHeaderText);
        Assert.Equal(wasMorning, viewModel.IsMorningSelected);
    }

    private static async Task<(JournalViewModel ViewModel, Mock<IUserProgressService> Progress, Mock<INavigationService> Navigation)>
        CreateWithSavedMoodAsync(IDialogService? dialogs = null, JournalEditorContext? editorContext = null,
            ITechniqueCatalogService? techniqueCatalog = null)
    {
        var progress = new Mock<IUserProgressService>();
        progress.Setup(p => p.GetMoodsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MoodEntryDTO> { new() { MoodEntryId = 1, MoodLevel = 2, RecordedAt = DateTime.UtcNow } });
        progress.Setup(p => p.GetRecentTechniqueCompletionsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        progress.Setup(p => p.GetJournalThoughtRecordsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var navigation = new Mock<INavigationService>();
        navigation.Setup(n => n.GoToCrisisHubAsync()).Returns(Task.CompletedTask);
        JournalViewModel viewModel = new(new JournalMoodLoader(progress.Object, new KeywordCrisisDetector()),
            editorContext ?? new JournalEditorContext(), dialogs ?? Mock.Of<IDialogService>(), navigation.Object,
            techniqueCatalog ?? Mock.Of<ITechniqueCatalogService>());
        await viewModel.ReloadAsync();
        return (viewModel, progress, navigation);
    }
}
