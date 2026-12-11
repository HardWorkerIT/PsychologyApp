using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Practice;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Donations;
using PsychologyApp.Presentation.Shared.UI.Components;
using PsychologyApp.Presentation.Shared.ViewModels;
using System.Windows.Input;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.PracticeCompletion;

public sealed class PracticeCompletionViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IUserProgressService _userProgressService;
    private readonly NextPracticeResolver _nextPracticeResolver;
    private readonly ICrisisDetector _crisisDetector;
    private readonly IDonationSupportService _donationSupportService;
    private TechniqueId? _nextTechniqueId;
    private readonly long? _sessionResultId;
    private int? _preIntensity;
    private long? _lifetimeCount;
    private bool _sessionOutcomeReviewed;
    private readonly SemaphoreSlim _reflectionGate = new(1, 1);
    private readonly SemaphoreSlim _postIntensityGate = new(1, 1);
    private int? _pendingPostIntensity;
    private bool _hasPendingPostIntensity;
    private long _postIntensityRevision;
    private bool _postIntensityEdited;
    private bool _hasPostIntensitySaveError;
    private string _savedReflectionNote = string.Empty;
    private string _journalReflectionNote = string.Empty;
    private bool _reflectionSaveFailed;
    private bool _leaving;
    private bool _showSupportPrompt;
    private bool _canSaveThoughtRecord;
    private bool _thoughtRecordSaved;
    private bool _thoughtRecordSaveFailed;
    private const long SupportPromptAfterCompletions = 5;
    private readonly PracticeMoodCheckIn _moodCheckIn;
    private readonly ITechniqueCatalogService? _techniqueCatalog;

    public PracticeCompletionViewModel(
        INavigationService navigationService,
        IUserProgressService userProgressService,
        NextPracticeResolver nextPracticeResolver,
        ICrisisDetector crisisDetector,
        IDonationSupportService donationSupportService,
        int activeDays,
        string? completedItemKey = null,
        long? sessionResultId = null,
        ITechniqueCatalogService? techniqueCatalog = null)
    {
        _navigationService = navigationService;
        _techniqueCatalog = techniqueCatalog;
        _userProgressService = userProgressService;
        _nextPracticeResolver = nextPracticeResolver;
        _crisisDetector = crisisDetector;
        _donationSupportService = donationSupportService;
        _moodCheckIn = new PracticeMoodCheckIn(userProgressService);
        _sessionResultId = sessionResultId;
        ActiveDays = activeDays;
        RecordMoodCommand = new AsyncCommand<object?>(async parameter =>
        {
            if (parameter is int moodLevel)
            {
                await RecordMoodAsync(moodLevel);
            }
            else if (parameter is string text && int.TryParse(text, out int parsed))
            {
                await RecordMoodAsync(parsed);
            }
        });
        NextPracticeCommand = new AsyncCommand(() => LeaveAsync(StartNextPracticeAsync));
        FinishCommand = new AsyncCommand(FinishAsync);
        SaveReflectionCommand = new AsyncCommand(SaveReflectionNoteAsync);
        RetryPostIntensityCommand = new AsyncCommand(SavePostIntensityAsync);
        SupportProjectCommand = new AsyncCommand(_donationSupportService.ShowTransferInstructionsAsync);
        DismissSupportPromptCommand = new Command(() => ShowSupportPrompt = false);
        CrisisCommand = new AsyncCommand(() => _navigationService.GoToCrisisHubAsync());
        ToggleAnswersCommand = new Command(() => IsAnswersExpanded = !IsAnswersExpanded);
        ToggleCheckInCommand = new Command(() => IsCheckInExpanded = !IsCheckInExpanded);
        ToggleFollowUpCommand = new Command(ToggleFollowUp);
        SaveThoughtRecordCommand = new AsyncCommand(SaveThoughtRecordAsync, () => CanSaveThoughtRecord);
        LoadBeforeMoodAsync().FireAndForget();
        LoadSessionOutcomeAsync(completedItemKey).FireAndForget();
        LoadLifetimeCountAsync().FireAndForget();
    }

    /// <summary>Days with a practice or a check-in among the last seven, as in the profile.</summary>
    public int ActiveDays { get; }

    // Only totals are celebrated: they only grow. Days in a row are not, since one missed day takes them back to zero.
    public bool IsLifetimeMilestone => _lifetimeCount is long total && AppStrings.IsLifetimeMilestone(total);
    public bool IsMilestone => IsLifetimeMilestone;
    public string CelebrationIconName => IsLifetimeMilestone
        ? LifetimeCelebrationIconName(_lifetimeCount!.Value)
        : MaterialIconNames.CheckCircle;
    public string TitleText => IsLifetimeMilestone
        ? AppStrings.PracticeLifetimeMilestoneTitle(_lifetimeCount!.Value)
        : AppStrings.PracticeCompletedTitle;
    public string BodyText => IsLifetimeMilestone
        ? AppStrings.PracticeLifetimeMilestoneBody(_lifetimeCount!.Value)
        : AppStrings.PracticeCompletedBody;

    private static string LifetimeCelebrationIconName(long total) => total switch
    {
        10 => MaterialIconNames.DoneAll,
        25 => MaterialIconNames.Insights,
        50 => MaterialIconNames.AutoAwesome,
        100 => MaterialIconNames.EmojiEvents,
        250 => MaterialIconNames.Favorite,
        500 or 1000 => MaterialIconNames.WorkspacePremium,
        _ => MaterialIconNames.CheckCircle
    };
    public string ActiveDaysValueText => ActiveDays > 0
        ? ActiveDays.ToString(System.Globalization.CultureInfo.CurrentCulture)
        : string.Empty;
    public string ActiveDaysLabelText => AppStrings.PracticeCompletionActiveDaysLabel;
    public bool HasActiveDays => IsLifetimeMilestone && ActiveDays > 0;
    public string FinishText => AppStrings.PracticeCompletionDone;
    public string FinishVariant => IsCrisis ? "Secondary" : "Primary";
    public string SaveReflectionText => AppStrings.JournalSaveLabel;
    public bool CanSaveThoughtRecord => _canSaveThoughtRecord && !_thoughtRecordSaved && !IsCrisis;
    public bool ShowThoughtRecordStatus => !IsCrisis && (_thoughtRecordSaved || _thoughtRecordSaveFailed);
    public string SaveThoughtRecordText => AppStrings.PracticeSaveThoughtRecord;
    public string ThoughtRecordStatus => _thoughtRecordSaved ? AppStrings.PracticeThoughtRecordSaved : AppStrings.JournalSaveFailed;
    public string IntensitySummaryText => AppStrings.PracticeIntensitySummary;
    public string DonationPromptTitle => AppStrings.DonatePromptTitle;
    public string DonationPromptBody => AppStrings.DonateBody;
    public string DonationButtonText => AppStrings.DonateButton;
    public string DonationNotNowText => AppStrings.DonateNotNow;
    public bool ShowSupportPrompt
    {
        get => _showSupportPrompt;
        private set
        {
            if (SetProperty(ref _showSupportPrompt, value))
            {
                OnPropertyChanged(nameof(HasFollowUp));
            }
        }
    }
    public string ReflectionQuestion => AppStrings.PracticeReflectionQuestion;
    public string ReflectionNotePlaceholder => AppStrings.PracticeReflectionNotePlaceholder;
    public string PostSudsLabel => AppStrings.PracticePostSudsLabel;

    private string _postIntensityText = string.Empty;
    public string PostIntensityText
    {
        get => _postIntensityText;
        set
        {
            if (!SetProperty(ref _postIntensityText, value))
            {
                return;
            }

            _postIntensityEdited = true;
            NotifySudsDelta();
            if (!string.IsNullOrWhiteSpace(value)
                && (!int.TryParse(value, out int valid) || valid is < 0 or > 10))
            {
                return;
            }

            _pendingPostIntensity = int.TryParse(value, out int parsed) ? parsed : null;
            _hasPendingPostIntensity = true;
            _postIntensityRevision++;
            HasPostIntensitySaveError = false;
            SavePostIntensityAsync().FireAndForget();
        }
    }

    public bool HasPostIntensitySaveError
    {
        get => _hasPostIntensitySaveError;
        private set => SetProperty(ref _hasPostIntensitySaveError, value);
    }

    public string PostIntensitySaveErrorText => AppStrings.PracticeIntensitySaveFailed;
    public string RetryPostIntensityText => AppStrings.RetryQuestion;

    public bool HasSudsDelta =>
        _preIntensity is >= 0 and <= 10
        && int.TryParse(_postIntensityText, out int post)
        && post is >= 0 and <= 10;

    public string SudsDeltaText => HasSudsDelta && int.TryParse(_postIntensityText, out int post) && _preIntensity is int pre
        ? AppStrings.PracticeSudsDelta(pre, post)
        : string.Empty;

    // A next practice is a suggestion, and none is offered when what was written reads like a crisis.
    private bool _hasNextPractice;
    public bool HasNextPractice
    {
        get => _sessionOutcomeReviewed && !_isCrisis && _hasNextPractice;
        private set
        {
            if (SetProperty(ref _hasNextPractice, value))
            {
                OnPropertyChanged(nameof(HasFollowUp));
            }
        }
    }

    public bool HasFollowUp => !IsCrisis && (HasNextPractice || ShowSupportPrompt);
    public string FollowUpText => AppStrings.PracticeCompletionMore;

    private bool _isFollowUpExpanded;
    public bool IsFollowUpExpanded => _isFollowUpExpanded;
    public string FollowUpGlyph => IsFollowUpExpanded ? "ExpandLess" : "ExpandMore";

    private bool _isAnswersExpanded;
    public bool IsAnswersExpanded
    {
        get => _isAnswersExpanded;
        private set
        {
            if (SetProperty(ref _isAnswersExpanded, value))
            {
                OnPropertyChanged(nameof(AnswersToggleGlyph));
                OnPropertyChanged(nameof(ShowNextStepPreview));
            }
        }
    }

    public string AnswersToggleGlyph => IsAnswersExpanded ? "ExpandLess" : "ExpandMore";

    private bool _isCheckInExpanded;
    public bool IsCheckInExpanded
    {
        get => _isCheckInExpanded;
        private set
        {
            if (SetProperty(ref _isCheckInExpanded, value))
            {
                OnPropertyChanged(nameof(CheckInToggleGlyph));
            }
        }
    }

    public string CheckInToggleGlyph => IsCheckInExpanded ? "ExpandLess" : "ExpandMore";

    /// <summary>
    /// Practice answers and the note are where people write what they would not say in the chat; they get the same local
    /// check as the journal and the chat, and the screen then offers the help page.
    /// </summary>
    private bool _isCrisis;
    public bool IsCrisis
    {
        get => _isCrisis;
        private set
        {
            if (SetProperty(ref _isCrisis, value))
            {
                OnPropertyChanged(nameof(HasNextPractice));
                OnPropertyChanged(nameof(HasFollowUp));
                OnPropertyChanged(nameof(FinishVariant));
                OnPropertyChanged(nameof(ShowNextStepPreview));
                NotifyThoughtRecord();
                ShowSupportPrompt = false;
            }
        }
    }

    public string CrisisText => AppStrings.PracticeCrisis;
    public string CrisisButtonText => AppStrings.CrisisHubTitle;

    private string _nextPracticeCaption = string.Empty;
    public string NextPracticeCaption
    {
        get => _nextPracticeCaption;
        private set => SetProperty(ref _nextPracticeCaption, value);
    }

    private string _nextPracticeTitle = string.Empty;
    public string NextPracticeTitle
    {
        get => _nextPracticeTitle;
        private set => SetProperty(ref _nextPracticeTitle, value);
    }

    private string _nextPracticeSubtitle = string.Empty;
    public string NextPracticeSubtitle
    {
        get => _nextPracticeSubtitle;
        private set => SetProperty(ref _nextPracticeSubtitle, value);
    }

    private string _nextPracticeReason = string.Empty;
    public string NextPracticeReason
    {
        get => _nextPracticeReason;
        private set => SetProperty(ref _nextPracticeReason, value);
    }

    private string _nextPracticeIcon = string.Empty;
    public string NextPracticeIcon
    {
        get => _nextPracticeIcon;
        private set => SetProperty(ref _nextPracticeIcon, value);
    }

    private int _beforeMoodLevel;
    public int BeforeMoodLevel
    {
        get => _beforeMoodLevel;
        private set
        {
            if (SetProperty(ref _beforeMoodLevel, value))
            {
                NotifyMoodDelta();
            }
        }
    }

    private int _selectedMoodLevel;
    public int SelectedMoodLevel
    {
        get => _selectedMoodLevel;
        private set
        {
            if (SetProperty(ref _selectedMoodLevel, value))
            {
                NotifyMoodDelta();
            }
        }
    }

    public bool HasMoodDelta =>
        BeforeMoodLevel >= 1 && SelectedMoodLevel >= 1 && BeforeMoodLevel != SelectedMoodLevel;

    public string MoodDeltaText => HasMoodDelta
        ? AppStrings.PracticeMoodDelta(BeforeMoodLevel, SelectedMoodLevel)
        : string.Empty;

    private string _reflectionNote = string.Empty;
    public bool CanWriteReflection => _sessionResultId.HasValue;
    public bool CanSaveReflection => CanWriteReflection && HasUnsavedReflection(ReflectionNote.Trim());
    public bool HasReflectionSaveError => _reflectionSaveFailed;
    public bool HasSavedReflection => !_reflectionSaveFailed && !CanSaveReflection && _savedReflectionNote.Length > 0;
    public string ReflectionSaveStatus => _reflectionSaveFailed
        ? AppStrings.PracticeReflectionSaveError
        : HasSavedReflection ? AppStrings.PracticeReflectionSaved : string.Empty;

    public string ReflectionNote
    {
        get => _reflectionNote;
        set
        {
            if (SetProperty(ref _reflectionNote, value ?? string.Empty))
            {
                if (!IsCrisis && _crisisDetector.IsCrisis(_reflectionNote))
                {
                    IsCrisis = true;
                }
                _reflectionSaveFailed = false;
                NotifyReflectionStatus();
            }
        }
    }

    public ICommand RecordMoodCommand { get; }
    public ICommand NextPracticeCommand { get; }
    public ICommand FinishCommand { get; }
    public ICommand SaveReflectionCommand { get; }
    public ICommand RetryPostIntensityCommand { get; }
    public ICommand CrisisCommand { get; }
    public ICommand ToggleAnswersCommand { get; }
    public ICommand ToggleCheckInCommand { get; }
    public ICommand ToggleFollowUpCommand { get; }
    public ICommand SaveThoughtRecordCommand { get; }
    public ICommand SupportProjectCommand { get; }
    public ICommand DismissSupportPromptCommand { get; }

    protected override void RefreshLocalizedProperties()
    {
        Notify(
            nameof(IsLifetimeMilestone),
            nameof(IsMilestone),
            nameof(CelebrationIconName),
            nameof(TitleText),
            nameof(BodyText),
            nameof(ActiveDaysValueText),
            nameof(ActiveDaysLabelText),
            nameof(HasActiveDays),
            nameof(FinishText),
            nameof(SaveReflectionText),
            nameof(SaveThoughtRecordText),
            nameof(ThoughtRecordStatus),
            nameof(IntensitySummaryText),
            nameof(ReflectionSaveStatus),
            nameof(DonationPromptTitle),
            nameof(DonationPromptBody),
            nameof(DonationButtonText),
            nameof(DonationNotNowText),
            nameof(ReflectionQuestion),
            nameof(FollowUpText),
            nameof(ReflectionNotePlaceholder),
            nameof(PostSudsLabel),
            nameof(PostIntensitySaveErrorText),
            nameof(RetryPostIntensityText),
            nameof(HasSudsDelta),
            nameof(SudsDeltaText),
            nameof(HasMoodDelta),
            nameof(MoodDeltaText),
            nameof(NextPracticeCaption),
            nameof(NextPracticeReason),
            nameof(CrisisText),
            nameof(CrisisButtonText));
    }

    private void NotifyMoodDelta()
    {
        OnPropertyChanged(nameof(HasMoodDelta));
        OnPropertyChanged(nameof(MoodDeltaText));
    }

    private void NotifySudsDelta()
    {
        OnPropertyChanged(nameof(HasSudsDelta));
        OnPropertyChanged(nameof(SudsDeltaText));
    }

    /// <summary>What the person wrote in the practice, question by question: the thought and its balanced answer side by side.</summary>
    public System.Collections.ObjectModel.ObservableCollection<PracticeAnswer> Answers { get; } = [];

    public bool HasAnswers => Answers.Count > 0;

    public string AnswersTitle => AppStrings.PracticeAnswersTitle;

    public PracticeAnswer? NextStepPreview { get; private set; }

    public PracticeAnswer? NextStepTimePreview { get; private set; }

    public bool ShowNextStepPreview => !IsCrisis && !IsAnswersExpanded && NextStepPreview is not null;

    public bool HasNextStepTimePreview => NextStepTimePreview is not null;

    private async Task<bool> ShowAnswersAsync(SessionResultDTO? result)
    {
        if (result is null || _techniqueCatalog is null || !Enum.TryParse(result.ItemKey, out TechniqueId techniqueId))
        {
            return false;
        }

        PsychologyApp.Application.Models.Practice.BuiltInTechniqueDefinition definition = await _techniqueCatalog.GetAsync(techniqueId);
        bool answersReadable = PracticeAnswers.TryFromPayload(result.PayloadJson, definition.Entries ?? [], out IReadOnlyList<PracticeAnswer> answers);
        bool crisis = PracticeAnswers.ReadLikeCrisis(answers, _crisisDetector);
        bool canSaveThoughtRecord = answersReadable && techniqueId == TechniqueId.ThoughtRecord
            && PracticeAnswers.ReadThoughtRecord(result.PayloadJson, definition.Entries ?? []) is not null;
        await Dispatcher.RunAsync(() =>
        {
            foreach (PracticeAnswer answer in answers)
            {
                Answers.Add(answer);
            }

            OnPropertyChanged(nameof(HasAnswers));
            IsCrisis |= crisis;
            NextStepPreview = answersReadable && !IsCrisis ? answers.FirstOrDefault(answer => answer.IsNextStep) : null;
            NextStepTimePreview = NextStepPreview is null ? null : answers.FirstOrDefault(answer => answer.IsNextStepTime);
            Notify(nameof(NextStepPreview), nameof(ShowNextStepPreview), nameof(NextStepTimePreview), nameof(HasNextStepTimePreview));
            _canSaveThoughtRecord = canSaveThoughtRecord;
            _thoughtRecordSaved = canSaveThoughtRecord && result.SavedToJournal;
            NotifyThoughtRecord();
        });

        return answersReadable;
    }

    private async Task SaveThoughtRecordAsync()
    {
        if (!CanSaveThoughtRecord || _sessionResultId is not long id)
        {
            return;
        }

        try
        {
            _thoughtRecordSaved = await _userProgressService.SaveThoughtRecordToJournalAsync(id);
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
        }

        _thoughtRecordSaveFailed = !_thoughtRecordSaved;
        NotifyThoughtRecord();
    }

    private void NotifyThoughtRecord() =>
        Notify(nameof(CanSaveThoughtRecord), nameof(ShowThoughtRecordStatus), nameof(ThoughtRecordStatus));

    private async Task LoadSessionOutcomeAsync(string? completedItemKey)
    {
        if (_sessionResultId is null)
        {
            return;
        }

        try
        {
            SessionResultDTO? result = await _userProgressService.GetSessionResultAsync(_sessionResultId.Value);
            if (_crisisDetector.IsCrisis(result?.Note))
            {
                await Dispatcher.RunAsync(() => IsCrisis = true);
            }
            bool outcomeReviewed = await ShowAnswersAsync(result);
            await Dispatcher.RunAsync(() =>
            {
                if (result?.PreIntensity is >= 0 and <= 10)
                {
                    _preIntensity = result.PreIntensity.Value;
                }

                if (!_postIntensityEdited && result?.PostIntensity is >= 0 and <= 10)
                {
                    _postIntensityText = result.PostIntensity.Value.ToString();
                    OnPropertyChanged(nameof(PostIntensityText));
                }

                NotifySudsDelta();
            });

            if (outcomeReviewed)
            {
                await Dispatcher.RunAsync(() =>
                {
                    _sessionOutcomeReviewed = true;
                    OnPropertyChanged(nameof(HasNextPractice));
                    TryShowSupportPrompt();
                });
                if (!IsCrisis)
                {
                    await LoadNextPracticeAsync(completedItemKey);
                }
            }
        }
        catch (Exception bestEffortError)
        {
            // The session outcome is optional; without a completed local safety review, no support prompt is shown.
            BestEffort.Report(bestEffortError);
        }
    }

    private async Task SavePostIntensityAsync()
    {
        if (_sessionResultId is null)
        {
            return;
        }

        await _postIntensityGate.WaitAsync();
        try
        {
            if (!_hasPendingPostIntensity)
            {
                return;
            }

            long revision = _postIntensityRevision;
            try
            {
                await _userProgressService.UpdateSessionResultPostIntensityAsync(_sessionResultId.Value, _pendingPostIntensity);
                if (_postIntensityRevision == revision)
                {
                    _hasPendingPostIntensity = false;
                    HasPostIntensitySaveError = false;
                }
            }
            catch (Exception saveError)
            {
                BestEffort.Report(saveError);
                if (_postIntensityRevision == revision)
                {
                    HasPostIntensitySaveError = true;
                }
            }
        }
        finally
        {
            _postIntensityGate.Release();
        }
    }

    private async Task LoadBeforeMoodAsync()
    {
        try
        {
            IReadOnlyList<MoodEntryDTO> recent = await _userProgressService.GetRecentMoodsAsync(3);
            MoodEntryDTO? today = recent.FirstOrDefault(entry => entry.RecordedAt.ToLocalTime().Date == DateTime.Today);
            if (today is not null && today.MoodLevel >= 1)
            {
                BeforeMoodLevel = today.MoodLevel;
            }
        }
        catch (Exception bestEffortError)
        {
            // Pre-mood is optional; completion still works without delta.
            BestEffort.Report(bestEffortError);
        }
    }

    private async Task LoadLifetimeCountAsync()
    {
        try
        {
            long lifetimeCount = await _userProgressService.CountTechniqueCompletionsAsync();
            await Dispatcher.RunAsync(() =>
            {
                _lifetimeCount = lifetimeCount;
                OnPropertyChanged(nameof(IsLifetimeMilestone));
                OnPropertyChanged(nameof(IsMilestone));
                OnPropertyChanged(nameof(CelebrationIconName));
                OnPropertyChanged(nameof(TitleText));
                OnPropertyChanged(nameof(BodyText));
                OnPropertyChanged(nameof(HasActiveDays));
                TryShowSupportPrompt();
            });
        }
        catch (Exception bestEffortError)
        {
            // Lifetime milestone celebration is a nice-to-have; completion still works without it.
            BestEffort.Report(bestEffortError);
        }
    }

    private async Task LoadNextPracticeAsync(string? completedItemKey)
    {
        if (string.IsNullOrWhiteSpace(completedItemKey)
            || completedItemKey.StartsWith("custom_", StringComparison.OrdinalIgnoreCase)
            || !Enum.TryParse(completedItemKey, out TechniqueId completedTechniqueId))
        {
            return;
        }

        try
        {
            NextPracticeResult? result = await _nextPracticeResolver.ResolveAsync(completedTechniqueId);
            if (result is null)
            {
                return;
            }

            _nextTechniqueId = result.TechniqueId;
            NextPracticeCaption = result.Caption;
            NextPracticeTitle = result.Title;
            NextPracticeSubtitle = result.Subtitle;
            NextPracticeReason = result.ReasonText;
            NextPracticeIcon = result.IconName;
            HasNextPractice = true;
        }
        catch (Exception bestEffortError)
        {
            // Next practice is optional; completion still works without it.
            BestEffort.Report(bestEffortError);
        }
    }

    private void TryShowSupportPrompt()
    {
        if (_showSupportPrompt
            || DonationConfiguration.HasShownSupportPrompt
            || !_donationSupportService.CanSupportProject
            || !_sessionOutcomeReviewed
            || _lifetimeCount is null
            || _lifetimeCount.Value < SupportPromptAfterCompletions
            || IsCrisis
            || (!string.IsNullOrWhiteSpace(_reflectionNote) && _crisisDetector.IsCrisis(_reflectionNote)))
        {
            return;
        }

        ShowSupportPrompt = true;
        if (IsFollowUpExpanded)
        {
            DonationConfiguration.MarkSupportPromptShown();
        }
    }

    private void ToggleFollowUp()
    {
        SetProperty(ref _isFollowUpExpanded, !IsFollowUpExpanded, nameof(IsFollowUpExpanded));
        OnPropertyChanged(nameof(FollowUpGlyph));
        if (IsFollowUpExpanded && ShowSupportPrompt)
        {
            DonationConfiguration.MarkSupportPromptShown();
        }
    }

    private async Task RecordMoodAsync(int moodLevel)
    {
        await _reflectionGate.WaitAsync();
        try
        {
            string note = ReflectionNote.Trim();
            await _moodCheckIn.SaveAsync(moodLevel, note.Length > 0 ? note : null);
            _journalReflectionNote = note;
            SelectedMoodLevel = moodLevel;
            await SaveReflectionNoteCoreAsync();
        }
        finally
        {
            _reflectionGate.Release();
        }
    }

    private async Task<bool> SaveReflectionNoteAsync()
    {
        await _reflectionGate.WaitAsync();
        try
        {
            return await SaveReflectionNoteCoreAsync();
        }
        finally
        {
            _reflectionGate.Release();
        }
    }

    private bool HasUnsavedReflection(string note) =>
        !string.Equals(note, _savedReflectionNote, StringComparison.Ordinal)
        || (SelectedMoodLevel >= 1 && !string.Equals(note, _journalReflectionNote, StringComparison.Ordinal));

    private async Task<bool> SaveReflectionNoteCoreAsync()
    {
        try
        {
            if (_sessionResultId is long resultId)
            {
                string note = ReflectionNote.Trim();
                while (HasUnsavedReflection(note))
                {
                    if (!string.Equals(note, _savedReflectionNote, StringComparison.Ordinal))
                    {
                        await _userProgressService.UpdateSessionResultNoteAsync(resultId, note);
                        _savedReflectionNote = note;
                    }
                    if (SelectedMoodLevel >= 1 && !string.Equals(note, _journalReflectionNote, StringComparison.Ordinal))
                    {
                        await _moodCheckIn.SaveAsync(SelectedMoodLevel, note.Length > 0 ? note : null);
                        _journalReflectionNote = note;
                    }
                    note = ReflectionNote.Trim();
                }
            }

            _reflectionSaveFailed = false;
        }
        catch (Exception error)
        {
            _reflectionSaveFailed = true;
            BestEffort.Report(error);
        }
        NotifyReflectionStatus();
        return !_reflectionSaveFailed;
    }

    private void NotifyReflectionStatus() =>
        Notify(nameof(CanSaveReflection), nameof(HasReflectionSaveError), nameof(HasSavedReflection), nameof(ReflectionSaveStatus));

    internal Task FinishAsync() => LeaveAsync(_navigationService.GoBackAsync);

    private async Task LeaveAsync(Func<Task> navigate)
    {
        if (_leaving)
        {
            return;
        }

        _leaving = true;
        try
        {
            do
            {
                if (!await SaveReflectionNoteAsync())
                {
                    return;
                }

                if (_sessionResultId.HasValue && _hasPendingPostIntensity)
                {
                    await SavePostIntensityAsync();
                    if (HasPostIntensitySaveError)
                    {
                        return;
                    }
                }
            } while (_sessionResultId.HasValue && (_hasPendingPostIntensity || CanSaveReflection));

            await navigate();
        }
        finally
        {
            _leaving = false;
        }
    }

    private async Task StartNextPracticeAsync()
    {
        if (!HasNextPractice || _nextTechniqueId is null)
        {
            return;
        }

        NavigationRunStatus status = await _navigationService.OpenNextPracticeAsync(_nextTechniqueId.Value);
        if (status is NavigationRunStatus.Failed or NavigationRunStatus.DroppedTimeout or NavigationRunStatus.DroppedBusy)
        {
            throw new InvalidOperationException("The next practice could not be opened.");
        }
    }
}
