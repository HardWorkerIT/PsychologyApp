using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Models.Practice.Techniques;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;

public partial class TechniqueSessionViewModel
{
    private Task _draftLoadTask = Task.CompletedTask;

    internal Task WaitForDraftLoadAsync() => _draftLoadTask;

    /// <summary>The practice has its own "tension before" step (breathing, thought record): the separate scale above is not shown.</summary>
    public bool AsksPreIntensity => CurrentStepIndex == 0 && !Entries.Any(e => e.Role == EntryFieldRole.IntensityBefore);

    protected override void OnTechniqueContentChanged()
    {
        WatchEntries();
        if (IsTechniqueLocalizationRefresh)
        {
            OnPropertyChanged(nameof(AsksPreIntensity));
            if (AppliedUiKind == TechniqueUiKind.Entry)
            {
                _entryDraftCoordinator.WireHandlers();
                Notify(nameof(NextStepText), nameof(CanFinish), nameof(IsCurrentEmpty), nameof(NextStepVariant));
            }

            return;
        }

        ResetWizardStep();
        OnPropertyChanged(nameof(AsksPreIntensity));

        if (AppliedUiKind == TechniqueUiKind.Entry)
        {
            _entryDraftCoordinator.WireHandlers();
            _draftLoadTask = LoadEntryDraftAsync();
            _draftLoadTask.FireAndForget();
        }

        LoadLastNoteAsync();
        OfferRecentProblemAsync().FireAndForget();
    }

    private async Task LoadEntryDraftAsync()
    {
        try
        {
            await _entryDraftCoordinator.LoadAsync(stepIndex =>
            {
                OnPropertyChanged(nameof(Entries));
                ResumeWhereLeft(stepIndex);
                Notify(nameof(NextStepText), nameof(CanFinish), nameof(IsCurrentEmpty), nameof(NextStepVariant));
            }, IsWizardMode ? CurrentStepIndex : null);
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
        }
    }

    public void SaveEntryDraftIfNeeded() => _entryDraftCoordinator.SaveIfNeeded();

    private async Task SaveDraftAndGoBackAsync()
    {
        await WaitForDraftLoadAsync();
        await _entryDraftCoordinator.SaveAsync();
        await GoBackAsync();
    }

    private void ResumeWhereLeft(int? savedStepIndex)
    {
        if (!IsWizardMode)
        {
            return;
        }

        int firstStep = savedStepIndex == 0 || !string.IsNullOrWhiteSpace(Entries[0].Text)
            ? 0
            : DefaultFirstStepIndex;
        // Drafts from before step tracking can only be restored from their answers.
        int resumedStep = savedStepIndex ?? PracticeAnswers.ResumeStep(Entries.Select(e => (string?)e.Text).ToList());
        bool firstStepChanged = _firstStepIndex != firstStep;
        _firstStepIndex = firstStep;
        resumedStep = Math.Max(firstStep, resumedStep);
        if (firstStepChanged && resumedStep == CurrentStepIndex)
        {
            NotifyStepChanged();
        }

        CurrentStepIndex = resumedStep;
    }

    private async Task CompleteSessionAsync()
    {
        if (!_sessionHelper.HasSavedResult)
        {
            await WaitForDraftLoadAsync();
            // The result is built from the persisted draft; do not let the debounce omit the user's last answer.
            await _entryDraftCoordinator.SaveAsync();
            await RememberProblemAsync();
            RememberTypedAnswers();
        }

        await _sessionHelper.CompleteAsync(
            _techniqueId.ToString(),
            ModuleName,
            PageName,
            _sessionStartedAt,
            RatingOf(EntryFieldRole.IntensityBefore) ?? TryGetPreIntensity(),
            RatingOf(EntryFieldRole.IntensityAfter),
            onSaved: _entryDraftCoordinator.MarkSessionCompletedAsync);
    }

    /// <summary>The 0..10 answer of the step with this role, when the practice has one and it was answered.</summary>
    private int? RatingOf(EntryFieldRole role) =>
        Entries.FirstOrDefault(e => e.Role == role) is { } entry && int.TryParse(entry.Text, out int value) && value is >= 0 and <= 10
            ? value
            : null;
}
