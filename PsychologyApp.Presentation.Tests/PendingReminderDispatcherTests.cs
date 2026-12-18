using Moq;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.App.Routes;
using PsychologyApp.Presentation.Shared.Navigation;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class PendingReminderDispatcherTests
{
    [Fact]
    public async Task Drain_OpensBothContentRemindersInOrderAfterUnlock()
    {
        Mock<INavigationService> navigation = new(MockBehavior.Strict);
        MockSequence sequence = new();
        navigation.InSequence(sequence).Setup(n => n.GoToReminderQuotesAsync()).ReturnsAsync(NavigationRunStatus.Completed);
        navigation.InSequence(sequence).Setup(n => n.GoToReminderChatAsync()).ReturnsAsync(NavigationRunStatus.Completed);
        PendingReminderDispatcher dispatcher = new(new InMemoryUserPreferencesStore(), () => navigation.Object);

        await dispatcher.OpenContentAsync(ContentReminder.Quotes, () => false);
        await dispatcher.OpenContentAsync(ContentReminder.Chat, () => false);
        await dispatcher.OpenContentAsync(ContentReminder.Quotes, () => false);
        navigation.VerifyNoOtherCalls();

        await dispatcher.DrainAsync(() => true);
        navigation.Verify(n => n.GoToReminderChatAsync(), Times.Never);
        await dispatcher.DrainAsync(() => true);
        await dispatcher.DrainAsync(() => true);

        navigation.Verify(n => n.GoToReminderQuotesAsync(), Times.Once);
        navigation.Verify(n => n.GoToReminderChatAsync(), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ContentReminder_WaitsForTheModalAndRetriesIfNavigationBecomesBlocked(bool quotes)
    {
        Mock<INavigationService> navigation = new();
        navigation.SetupSequence(n => n.GoToReminderQuotesAsync())
            .ReturnsAsync(NavigationRunStatus.DroppedInactiveSource).ReturnsAsync(NavigationRunStatus.Completed);
        navigation.SetupSequence(n => n.GoToReminderChatAsync())
            .ReturnsAsync(NavigationRunStatus.DroppedInactiveSource).ReturnsAsync(NavigationRunStatus.Completed);
        PendingReminderDispatcher dispatcher = new(new InMemoryUserPreferencesStore(), () => navigation.Object);

        await dispatcher.OpenContentAsync(quotes ? ContentReminder.Quotes : ContentReminder.Chat, () => false);
        navigation.VerifyNoOtherCalls();

        await dispatcher.DrainAsync(() => true);
        await dispatcher.DrainAsync(() => true);
        await dispatcher.DrainAsync(() => true);

        navigation.Verify(n => n.GoToReminderQuotesAsync(), Times.Exactly(quotes ? 2 : 0));
        navigation.Verify(n => n.GoToReminderChatAsync(), Times.Exactly(quotes ? 0 : 2));
    }

    [Fact]
    public async Task Drain_DoesNotOpenJournalOverAnAlreadyOpenReminderDestination()
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingOpenJournal();
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.GoToReminderQuotesAsync()).ReturnsAsync(NavigationRunStatus.DroppedDuplicate);
        PendingReminderDispatcher dispatcher = new(preferences, () => navigation.Object);

        await dispatcher.OpenContentAsync(ContentReminder.Quotes, () => false);
        await dispatcher.DrainAsync(() => true);

        navigation.Verify(n => n.GoToReminderQuotesAsync(), Times.Once);
        navigation.Verify(n => n.OpenReminderJournalAsync(), Times.Never);
        Assert.True(preferences.ConsumePendingOpenJournal());
    }

    [Fact]
    public async Task Drain_ReplaysPendingRemindersAfterUnlock()
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingTechnique(TechniqueId.Spin);
        preferences.SetPendingOpenJournal();
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin)).ReturnsAsync(NavigationRunStatus.Completed);
        navigation.Setup(n => n.OpenReminderJournalAsync()).ReturnsAsync(NavigationRunStatus.Completed);
        PendingReminderDispatcher dispatcher = new(preferences, () => navigation.Object);

        await dispatcher.DrainAsync(() => false);
        navigation.VerifyNoOtherCalls();

        await dispatcher.DrainAsync(() => true);
        navigation.Verify(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin), Times.Once);
        navigation.Verify(n => n.OpenReminderJournalAsync(), Times.Never);

        await dispatcher.DrainAsync(() => true);
        navigation.Verify(n => n.OpenReminderJournalAsync(), Times.Once);
        Assert.False(preferences.ConsumePendingOpenJournal());
    }

    [Fact]
    public async Task OpenPractice_DeliversASecondRequestAfterTheFirstPushSettles()
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingTechnique(TechniqueId.Spin);
        TaskCompletionSource<NavigationRunStatus> firstPush = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin)).Returns(firstPush.Task);
        navigation.Setup(n => n.OpenReminderTechniqueAsync(TechniqueId.Comparison)).ReturnsAsync(NavigationRunStatus.Completed);
        PendingReminderDispatcher dispatcher = new(preferences, () => navigation.Object);

        Task<bool> first = dispatcher.OpenPracticeAsync(() => true);
        preferences.SetPendingTechnique(TechniqueId.Comparison);
        Task<bool> second = dispatcher.OpenPracticeAsync(() => true);
        firstPush.SetResult(NavigationRunStatus.Completed);
        await Task.WhenAll(first, second);

        navigation.Verify(n => n.OpenReminderTechniqueAsync(TechniqueId.Comparison), Times.Once);
        Assert.Null(preferences.ConsumePendingTechnique());
    }

    [Theory]
    [InlineData(NavigationRunStatus.Completed, false)]
    [InlineData(NavigationRunStatus.DroppedDuplicate, false)]
    [InlineData(NavigationRunStatus.DroppedTimeout, true)]
    [InlineData(NavigationRunStatus.DroppedInactiveSource, true)]
    public async Task OpenPractice_RetainsRequestsThatDidNotOpen(NavigationRunStatus status, bool pending)
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingTechnique(TechniqueId.Spin);
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin)).ReturnsAsync(status);
        PendingReminderDispatcher dispatcher = new(preferences, () => navigation.Object);

        await dispatcher.OpenPracticeAsync(() => true);

        navigation.Verify(n => n.OpenReminderTechniqueAsync(TechniqueId.Spin), Times.Once);
        Assert.Equal(pending ? TechniqueId.Spin : (TechniqueId?)null, preferences.ConsumePendingTechnique());
    }

    [Theory]
    [InlineData(NavigationRunStatus.Completed, false)]
    [InlineData(NavigationRunStatus.DroppedTimeout, true)]
    [InlineData(NavigationRunStatus.DroppedInactiveSource, true)]
    [InlineData(NavigationRunStatus.Failed, true)]
    public async Task OpenJournal_RetainsRequestsThatDidNotOpen(NavigationRunStatus status, bool pending)
    {
        InMemoryUserPreferencesStore preferences = new();
        preferences.SetPendingOpenJournal();
        Mock<INavigationService> navigation = new();
        navigation.Setup(n => n.OpenReminderJournalAsync()).ReturnsAsync(status);
        PendingReminderDispatcher dispatcher = new(preferences, () => navigation.Object);

        await dispatcher.OpenJournalAsync(() => true);

        navigation.Verify(n => n.OpenReminderJournalAsync(), Times.Once);
        Assert.Equal(pending, preferences.ConsumePendingOpenJournal());
    }
}
