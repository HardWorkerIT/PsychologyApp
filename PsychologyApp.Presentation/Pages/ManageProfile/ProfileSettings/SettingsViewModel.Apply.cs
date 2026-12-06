using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Shared.Services.Preferences;

namespace PsychologyApp.Presentation.Pages.ManageProfile.ProfileSettings;

public partial class SettingsViewModel
{
    /// <summary>
    /// Every choice shows at once and is kept; leaving keeps a change still waiting for its save. Leaving used to undo it, so a theme
    /// picked just before going back was lost, and the separate "Apply" button and its dialog only repeated what had happened.
    /// </summary>
    private async Task SaveAndGoBackAsync()
    {
        bool pending = _autoSaveDebounceCts is not null;
        CancelPendingAutoSave();
        if (pending)
        {
            await PersistSettingsAsync(CancellationToken.None);
        }

        await _navigationService.GoBackAsync();
    }

    private async Task ReplayOnboardingAsync()
    {
        _userPreferencesStore.ResetOnboardingCompletion();
        await _navigationService.ShowOnboardingAsync();
    }

    private void QueueAutoSave()
    {
        CancelPendingAutoSave();
        CancellationTokenSource debounce = new();
        _autoSaveDebounceCts = debounce;
        AutoSaveAsync(debounce.Token).FireAndForget();
    }

    private void CancelPendingAutoSave()
    {
        _autoSaveDebounceCts?.Cancel();
        _autoSaveDebounceCts?.Dispose();
        _autoSaveDebounceCts = null;
    }

    private async Task AutoSaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(AutoSaveDebounceDelay, cancellationToken);
            await PersistSettingsAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Debounce canceled by next change or explicit manual save.
        }
    }

    private async Task PersistSettingsAsync(CancellationToken cancellationToken)
    {
        await _saveLock.WaitAsync(cancellationToken);
        try
        {
            await _userPreferencesStore.SaveAsync(BuildCurrentState(), cancellationToken);
            _savedState = _userPreferencesStore.Load();
            _userPreferencesStore.ApplyAll();
            try
            {
                await _languageContentReloader.EnsureReloadedAsync();
            }
            catch (Exception error)
            {
                // A failed quote refresh must not keep an old reminder schedule active.
                BestEffort.Report(error);
            }

            if (await TryUpdateReminderAsync(
                _practiceReminderState.PracticeRemindersEnabled != _savedState.PracticeRemindersEnabled,
                _practiceReminderState.Language != _savedState.Language || _practiceReminderState.PracticeReminderHour != _savedState.PracticeReminderHour || _practiceReminderState.OnboardingConcern != _savedState.OnboardingConcern,
                _practiceReminderCoordinator.SyncAsync, _practiceReminderCoordinator.RescheduleAsync))
            {
                _practiceReminderState = _savedState;
            }

            if (await TryUpdateReminderAsync(
                _quoteReminderState.QuoteRemindersEnabled != _savedState.QuoteRemindersEnabled,
                _quoteReminderState.Language != _savedState.Language || _quoteReminderState.QuoteReminderHour != _savedState.QuoteReminderHour,
                _quoteReminderCoordinator.SyncAsync, _quoteReminderCoordinator.RescheduleAsync))
            {
                _quoteReminderState = _savedState;
            }

            if (await TryUpdateReminderAsync(
                _moodReminderState.MoodRemindersEnabled != _savedState.MoodRemindersEnabled,
                _moodReminderState.Language != _savedState.Language || _moodReminderState.MoodReminderHour != _savedState.MoodReminderHour,
                _moodReminderCoordinator.SyncAsync, _moodReminderCoordinator.RescheduleAsync))
            {
                _moodReminderState = _savedState;
            }

            if (await TryUpdateReminderAsync(
                _chatReminderState.ChatRemindersEnabled != _savedState.ChatRemindersEnabled,
                _chatReminderState.Language != _savedState.Language || _chatReminderState.ChatReminderHour != _savedState.ChatReminderHour,
                _chatReminderCoordinator.SyncAsync, _chatReminderCoordinator.RescheduleAsync))
            {
                _chatReminderState = _savedState;
            }
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private static async Task<bool> TryUpdateReminderAsync(
        bool enabledChanged, bool scheduleChanged, Func<CancellationToken, Task> sync, Func<CancellationToken, Task> reschedule)
    {
        try
        {
            if (enabledChanged)
            {
                await sync(CancellationToken.None);
            }
            else if (scheduleChanged)
            {
                await reschedule(CancellationToken.None);
            }

            return true;
        }
        catch (Exception error)
        {
            // Retry this reminder on the next save; the other reminder settings still take effect now.
            BestEffort.Report(error);
            return false;
        }
    }
}
