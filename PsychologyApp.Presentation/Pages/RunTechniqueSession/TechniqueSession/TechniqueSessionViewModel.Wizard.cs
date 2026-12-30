using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.UI.Components;
using PsychologyApp.Domain.Practice;
using System.Windows.Input;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;

public partial class TechniqueSessionViewModel
{
    private int _currentStepIndex;
    private int _firstStepIndex;

    private int DefaultFirstStepIndex =>
        _techniqueId is TechniqueId.Breathing or TechniqueId.Balloons or TechniqueId.BusyMind
            or TechniqueId.CyclicSigh or TechniqueId.MuscleRelax or TechniqueId.SensoryComfort or TechniqueId.UrgeSurfing
            or TechniqueId.BodyScan or TechniqueId.Flashback
        && Entries.Count >= 3 && Entries[0].Role == EntryFieldRole.IntensityBefore ? 1 : 0;

    public int CurrentStepIndex
    {
        get => _currentStepIndex;
        private set
        {
            if (SetProperty(ref _currentStepIndex, value))
            {
                NotifyStepChanged();
            }
        }
    }

    /// <summary>Shows step-by-step navigation only when there is more than one field to fill in.</summary>
    public bool IsWizardMode => Entries.Count > 1;

    public EntryItem? CurrentEntry => Entries.Count == 0
        ? null
        : Entries[Math.Clamp(CurrentStepIndex, 0, Entries.Count - 1)];

    public bool CanGoToPreviousStep => CurrentStepIndex > _firstStepIndex;

    public bool CanGoToNextStep => IsWizardMode && CurrentStepIndex < Entries.Count - 1;

    public double StepProgress => IsWizardMode ? (CurrentStepIndex - _firstStepIndex + 1d) / (Entries.Count - _firstStepIndex) : 0;

    public string StepProgressText => IsWizardMode
        ? AppStrings.TechniqueStepProgress(CurrentStepIndex - _firstStepIndex + 1, Entries.Count - _firstStepIndex)
        : string.Empty;

    /// <summary>
    /// A multi-step session can be finished on the last step, or earlier once something has been written: every field is optional,
    /// and a short practice is better than an abandoned one.
    /// </summary>
    public bool CanFinish => !IsWizardMode || !CanGoToNextStep || Entries.Any(e => !string.IsNullOrWhiteSpace(e.Text));

    public string PreviousStepText => AppStrings.TechniqueStepBack;

    /// <summary>"Skip" while the current step is empty, so moving on without an answer is an obvious, allowed choice.</summary>
    private bool IsExerciseStep => DefaultFirstStepIndex == 1 && CurrentStepIndex == 1
        || _techniqueId is (TechniqueId.ExternalOrientation or TechniqueId.PauseBeforeReaction) && CurrentStepIndex == 0
        || _techniqueId == TechniqueId.Flashback && CurrentStepIndex == 2;

    public string NextStepText => IsExerciseStep
        ? AppStrings.TechniqueContinueBadge
        : string.IsNullOrWhiteSpace(CurrentEntry?.Text) ? AppStrings.TechniqueStepSkip : AppStrings.TechniqueStepNext;

    public bool IsSingleStep => !IsWizardMode;

    public bool IsCurrentEmpty => string.IsNullOrWhiteSpace(CurrentEntry?.Text);

    /// <summary>The look of the forward button: filled once the step has an answer, outlined while it would only skip.</summary>
    public string NextStepVariant => IsCurrentEmpty && !IsExerciseStep ? "Secondary" : "Primary";

    public ICommand PreviousStepCommand { get; private set; } = default!;
    public ICommand NextStepCommand { get; private set; } = default!;

    private void InitializeWizardCommands()
    {
        PreviousStepCommand = new DebouncedCommand(() =>
        {
            if (CanGoToPreviousStep)
            {
                CurrentStepIndex--;
                _entryDraftCoordinator.UpdateStep(CurrentStepIndex);
            }
        });
        NextStepCommand = new DebouncedCommand(() =>
        {
            if (!CanGoToNextStep)
            {
                return;
            }

            CurrentStepIndex++;
            _entryDraftCoordinator.UpdateStep(CurrentStepIndex);
            _haptics.EntryAdded();
        });
    }

    private void ResetWizardStep()
    {
        // Keep canonical answer indexes so old drafts and completed sessions remain readable.
        _firstStepIndex = DefaultFirstStepIndex;
        _currentStepIndex = _firstStepIndex;
        OnPropertyChanged(nameof(CurrentStepIndex));
        NotifyStepChanged();
    }

    private void NotifyStepChanged()
    {
        OnPropertyChanged(nameof(CurrentEntry));
        OnPropertyChanged(nameof(IsWizardMode));
        OnPropertyChanged(nameof(CanGoToPreviousStep));
        OnPropertyChanged(nameof(CanGoToNextStep));
        OnPropertyChanged(nameof(StepProgressText));
        OnPropertyChanged(nameof(StepProgress));
        OnPropertyChanged(nameof(CanFinish));
        OnPropertyChanged(nameof(IsSingleStep));
        OnPropertyChanged(nameof(AsksPreIntensity));
        OnPropertyChanged(nameof(IsCurrentEmpty));
        OnPropertyChanged(nameof(NextStepVariant));
        OnPropertyChanged(nameof(NextStepText));
        OfferPhrasesForCurrentStep();
    }
}
