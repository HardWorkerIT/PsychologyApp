using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.App.Routes;

internal enum ContentReminder
{
    Quotes,
    Chat
}

internal sealed class PendingReminderDispatcher(
    IUserPreferencesStore preferences,
    Func<INavigationService> navigation)
{
    private Task<bool>? _openingPractice;
    private ContentReminder? _pendingContent;
    private Task<bool>? _openingContent;

    internal async Task OpenContentAsync(ContentReminder reminder, Func<bool> canOpen)
    {
        _pendingContent = reminder;
        while (_openingContent is { IsCompleted: false } opening)
        {
            await opening;
        }

        await DeliverContentAsync(canOpen);
    }

    private Task<bool> DeliverContentAsync(Func<bool> canOpen) =>
        _openingContent is { IsCompleted: false } opening
            ? opening
            : (_openingContent = OpenPendingContentAsync(canOpen));

    private async Task<bool> OpenPendingContentAsync(Func<bool> canOpen)
    {
        if (!canOpen() || _pendingContent is not { } reminder)
        {
            return false;
        }

        _pendingContent = null;
        NavigationRunStatus status = NavigationRunStatus.Failed;
        try
        {
            INavigationService service = navigation();
            status = await (reminder == ContentReminder.Quotes
                ? service.GoToReminderQuotesAsync()
                : service.GoToReminderChatAsync());
            return status is NavigationRunStatus.Completed or NavigationRunStatus.DroppedDuplicate;
        }
        finally
        {
            if (status is not (NavigationRunStatus.Completed or NavigationRunStatus.DroppedDuplicate))
            {
                _pendingContent ??= reminder;
            }
        }
    }

    internal async Task<bool> OpenPracticeAsync(Func<bool> canOpen)
    {
        while (_openingPractice is { IsCompleted: false } opening)
        {
            await opening;
        }

        _openingPractice = OpenPracticeCoreAsync(canOpen);
        return await _openingPractice;
    }

    private async Task<bool> OpenPracticeCoreAsync(Func<bool> canOpen)
    {
        if (!canOpen() || preferences.ConsumePendingTechnique() is not TechniqueId techniqueId)
        {
            return false;
        }

        NavigationRunStatus status = NavigationRunStatus.Failed;
        try
        {
            status = await navigation().OpenReminderTechniqueAsync(techniqueId);
            return status is NavigationRunStatus.Completed or NavigationRunStatus.DroppedDuplicate;
        }
        finally
        {
            if (status is not (NavigationRunStatus.Completed or NavigationRunStatus.DroppedDuplicate))
            {
                preferences.RestorePendingTechnique(techniqueId);
            }
        }
    }

    internal async Task OpenJournalAsync(Func<bool> canOpen)
    {
        if (!canOpen() || !preferences.ConsumePendingOpenJournal())
        {
            return;
        }

        NavigationRunStatus status = NavigationRunStatus.Failed;
        try
        {
            status = await navigation().OpenReminderJournalAsync();
        }
        finally
        {
            if (status != NavigationRunStatus.Completed)
            {
                preferences.SetPendingOpenJournal();
            }
        }
    }

    internal async Task DrainAsync(Func<bool> canOpen)
    {
        // A tab switch can trigger another drain while opening the practice. Let that navigation settle first.
        if (_openingPractice is { IsCompleted: false } opening && await opening)
        {
            return;
        }

        // Stop after a push so a second reminder cannot cover the screen that just opened.
        if (_openingContent is { IsCompleted: false } content && await content)
        {
            return;
        }

        if (await OpenPracticeAsync(canOpen))
        {
            return;
        }

        if (!await DeliverContentAsync(canOpen))
        {
            await OpenJournalAsync(canOpen);
        }
    }
}
