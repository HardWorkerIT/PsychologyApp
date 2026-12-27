using System.Collections.ObjectModel;
using System.ComponentModel;
using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.Practice;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Domain.UserProgress;
using PsychologyApp.Presentation.Core.Charts;
using PsychologyApp.Presentation.Entities.Journal;
using PsychologyApp.Presentation.Features.ManageJournal;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.ViewModels;
using System.Windows.Input;

namespace PsychologyApp.Presentation.Pages.ManageJournal.Journal;

public sealed class JournalViewModel : BaseViewModel
{
    private const int ThoughtRecordPageSize = 10;
    private readonly JournalMoodLoader _journalMoodLoader;
    private readonly JournalEditorContext _editorContext;
    private readonly IDialogService _dialogService;
    private readonly INavigationService _navigationService;
    private readonly ITechniqueCatalogService _techniqueCatalog;
    private int _thoughtRecordOffset;
    private int _thoughtRecordGeneration;
    private bool _hasThoughtRecords;
    private bool _thoughtRecordsExpanded;
    private bool _hasMoreThoughtRecords;
    private bool _thoughtRecordsLoadFailed;
    private bool _thoughtRecordsCheckFailed;
    private readonly SemaphoreSlim _moodSaveGate = new(1, 1);
    private int _loadGeneration;
    private long _noteRevision;
    private long _moodRevision;
    private long? _editorEntryId;
    private bool _isEditorLoading = true;
    private bool _editorLoadFailed;
    private DateOnly _editorDay = DateOnly.FromDateTime(DateTime.Today);
    private DateOnly _weekStripEnd = DateOnly.FromDateTime(DateTime.Today);
    private JournalCheckInSlot _editorSlot =
        MoodCheckInSlotPolicy.IsMorningLocalHour(DateTime.Now.Hour)
            ? JournalCheckInSlot.Morning
            : JournalCheckInSlot.Evening;
    private CancellationTokenSource? _noteSaveCts;
    private bool _suppressNoteAutosave;
    private bool _noteDirty;
    private bool _moodDirty;
    private bool _moodSaveFailed;
    private string? _crisisOfferedForNote;
    private bool _noteLooksLikeCrisis;
    private bool _factorsOpened;
    private string _loadedLanguageKey = AppStrings.Language;

    /// <summary>
    /// The selected check-in has not been resolved from storage yet: visible entry data may belong to another day or slot, so edits
    /// stay disabled until its snapshot arrives.
    /// </summary>
    private bool _editorStale = true;
    private long? _selectedTimelineEntryId;

    public JournalViewModel(
        JournalMoodLoader journalMoodLoader,
        JournalEditorContext editorContext,
        IDialogService dialogService,
        INavigationService navigationService,
        ITechniqueCatalogService techniqueCatalog)
    {
        _journalMoodLoader = journalMoodLoader;
        _editorContext = editorContext;
        _dialogService = dialogService;
        _navigationService = navigationService;
        _techniqueCatalog = techniqueCatalog;
        ToggleThoughtRecordsCommand = new AsyncCommand(ToggleThoughtRecordsAsync);
        LoadMoreThoughtRecordsCommand = new AsyncCommand(LoadThoughtRecordsAsync);
        RetryThoughtRecordsCheckCommand = new AsyncCommand(RefreshThoughtRecordsAsync);
        BindNavigation(navigationService);
        ModuleName = AppStrings.JournalTitle;
        PageName = AppStrings.JournalTitle;
        OpenOverviewCommand = new AsyncCommand(async () =>
        {
            await FlushPendingNoteSaveAsync();
            await navigationService.GoToJournalOverviewAsync();
        });
        OpenTimelineCommand = new AsyncCommand(async () =>
        {
            await FlushPendingNoteSaveAsync();
            await navigationService.GoToJournalTimelineAsync();
        });
        SelectSlotCommand = new Command<object?>(parameter =>
        {
            JournalCheckInSlot? slot = parameter switch
            {
                "morning" => JournalCheckInSlot.Morning,
                "evening" => JournalCheckInSlot.Evening,
                _ => null
            };
            if (slot is not null)
            {
                SelectSlotAsync(slot.Value).FireAndForget();
            }
        });
        FlushNoteCommand = new AsyncCommand(() => _editorContext.PendingTarget.HasValue
            ? ReloadAsync() : FlushPendingNoteSaveAsync(reload: true));
        ReloadCommand = new AsyncCommand(ReloadAsync);
        RetryEditorLoadCommand = new AsyncCommand(() => LoadAsync());
        ShowFactorsCommand = new Command(() =>
        {
            _factorsOpened = true;
            NotifyFactors();
        });
        OpenLowMoodBreathCommand = new AsyncCommand(async () =>
        {
            await FlushPendingNoteSaveAsync();
            await navigationService.GoToTechniqueAsync(TechniqueId.CyclicSigh);
        });
        OpenLowMoodAnchorsCommand = new AsyncCommand(async () =>
        {
            await FlushPendingNoteSaveAsync();
            await navigationService.GoToAnchorThoughtsAsync();
        });
        // The page already flushes notes when leaving. Urgent help must also open while that write is unavailable.
        OpenLowMoodHelpCommand = new AsyncCommand(navigationService.GoToCrisisHubAsync);
        RecordMoodCommand = new AsyncCommand<object?>(async parameter =>
        {
            int level = parameter switch
            {
                int value => value,
                string text when int.TryParse(text, out int parsed) => parsed,
                _ => 0
            };

            if (level is >= 1 and <= 5 && IsEditorReady)
            {
                Interlocked.Increment(ref _moodRevision);
                _moodDirty = true;
                SelectedMoodLevel = level;
                NotifyMoodSaveStatus();
                await SaveMoodAsync();
            }
        });
        ToggleFactorCommand = new Command<object?>(parameter =>
        {
            string? key = parameter switch
            {
                string text => text,
                JournalActivityChip chip => chip.Key,
                _ => null
            };
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            JournalNote = JournalNoteFactors.ToggleFactor(JournalNote, key);
            SyncActivityChips();
        });
        SelectDayCommand = new Command<object?>(parameter =>
        {
            DateOnly? day = parameter switch
            {
                DateOnly date => date,
                JournalDayChip chip => chip.Date,
                _ => null
            };

            if (day is null)
            {
                return;
            }

            SelectDayAsync(day.Value).FireAndForget();
        });

        ActivityChips = new ObservableCollection<JournalActivityChip>(
            JournalNoteFactors.PrimaryKeys.Select(key => new JournalActivityChip
            {
                Key = key,
                Label = JournalNoteFactors.GetLabel(key)
            }));

    }

    public string PageTitle => AppStrings.JournalTitle;
    /// <summary>The question of the day as the field's hint, so the note card has no block of its own above the field.</summary>
    public string NotePlaceholder => ShowPrompt ? PromptText : AppStrings.JournalPastDayPlaceholder;
    public string LowMoodTitle => AppStrings.JournalLowMoodTitle;
    public string LowMoodBreathText => AppStrings.JournalLowMoodBreath;
    public string LowMoodAnchorsText => AppStrings.JournalLowMoodAnchors;
    public string LowMoodHelpText => AppStrings.JournalLowMoodHelp;
    public string OpenOverviewLabel => AppStrings.JournalOpenOverview;
    public string OpenTimelineLabel => AppStrings.JournalOpenTimeline;
    public string EarlierWeeksText => AppStrings.JournalEarlierWeeks;
    public string SlotMorningLabel => AppStrings.JournalSlotMorning;
    public string EmptyTitle => AppStrings.JournalEmptyTitle;
    public string EmptyBody => AppStrings.JournalEmptyBody;
    public string EmptyPrivacy => AppStrings.JournalEmptyPrivacy;
    public string FactorsShowText => AppStrings.JournalFactorsShow;
    public string EditorLoadingText => AppStrings.SkeletonLoadingLabel;
    public string EditorLoadFailedText => AppStrings.LoadFailed;
    public string EditorRetryText => AppStrings.RetryQuestion;

    public string PromptText => AppStrings.JournalPrompt(JournalPrompts.For(_editorDay));

    /// <summary>
    /// Only today: most questions ask about today or now ("What was easier today?"), which reads wrong over Monday's note. A past
    /// day gets a plain note.
    /// </summary>
    public bool ShowPrompt => IsToday;

    private bool IsToday => _editorDay == DateOnly.FromDateTime(DateTime.Today);

    private JournalMoodStats? _weekStats;
    public bool HasWeekStats => _weekStats?.HasStats == true;

    /// <summary>The week's figures in one quiet line under the strip; the overview has them in full.</summary>
    public string WeekSummaryText => _weekStats is { HasStats: true } stats
        ? AppStrings.JournalWeekSummary(stats.CheckInCount, stats.AverageMoodDisplay)
        : string.Empty;

    /// <summary>
    /// Nothing this week and nothing chosen yet today: the page is a single welcome with the faces on it, not empty cards. The faces
    /// stay on this screen, so the first check-in is still one tap.
    /// </summary>
    public bool ShowEmptyState =>
        !HasWeekStats && !HasMoodSelected && _editorDay == DateOnly.FromDateTime(DateTime.Today);

    /// <summary>
    /// The last seven days, a dot of the mood under each date; the card under it is the day chosen here. A whole month here took half
    /// the screen for a few marked days; it is in the overview.
    /// </summary>
    public bool ShowCalendar => !ShowEmptyState;

    private bool _hasEarlierEntries;

    /// <summary>The way to the overview on a quiet week, for someone with check-ins from before it; a newcomer has nothing to look back on.</summary>
    public bool ShowEarlierWeeks => ShowEmptyState && _hasEarlierEntries;

    /// <summary>The factors fold away behind one link until they are wanted; a note that already has some shows them.</summary>
    public bool ShowFactors => _factorsOpened || ActivityChips.Any(chip => chip.IsActive);
    public bool ShowFactorsLink => !ShowFactors;

    private string _onThisDay = string.Empty;
    public string OnThisDayText
    {
        get => _onThisDay;
        private set
        {
            if (SetProperty(ref _onThisDay, value))
            {
                OnPropertyChanged(nameof(HasOnThisDay));
            }
        }
    }

    public bool HasOnThisDay => OnThisDayText.Length > 0;
    public string SlotEveningLabel => AppStrings.JournalSlotEvening;

    /// <summary>The day chosen in the calendar, above its morning and evening.</summary>
    public string DayHeaderText => AppStrings.JournalEditorDayTitle(_editorDay);

    private JournalSlotPreview? _morning;
    private JournalSlotPreview? _evening;

    public bool IsMorningSelected => _editorSlot == JournalCheckInSlot.Morning;
    public bool IsEveningSelected => _editorSlot == JournalCheckInSlot.Evening;
    public bool HasMorning => _morning is not null;
    public bool HasEvening => _evening is not null;
    public bool IsMorningEmpty => _morning is null;
    public bool IsEveningEmpty => _evening is null;

    public int? MorningTileLevel => _morning?.MoodLevel;
    public int? EveningTileLevel => _evening?.MoodLevel;
    public int MorningMoodLevel => _morning?.MoodLevel ?? 0;
    public int EveningMoodLevel => _evening?.MoodLevel ?? 0;
    public string MorningIcon => MoodPalette.IconName(MorningMoodLevel);
    public string EveningIcon => MoodPalette.IconName(EveningMoodLevel);
    public string MorningSubtitle => SlotSubtitle(_morning);
    public string EveningSubtitle => SlotSubtitle(_evening);

    /// <summary>What a screen reader says for a row: the slot, then its mood in words and its note, or that it is still to fill.</summary>
    public string MorningDescription => SlotDescription(AppStrings.JournalSlotMorning, _morning);
    public string EveningDescription => SlotDescription(AppStrings.JournalSlotEvening, _evening);

    private static string SlotSubtitle(JournalSlotPreview? slot) =>
        slot is null ? AppStrings.JournalSlotAdd : slot.Note ?? AppStrings.MoodLevelName(slot.MoodLevel);

    private static string SlotDescription(string slotName, JournalSlotPreview? slot) =>
        slot is null
            ? slotName + ". " + AppStrings.JournalSlotAdd
            : slotName + ". " + AppStrings.MoodLevelName(slot.MoodLevel) + (slot.Note is null ? string.Empty : ". " + slot.Note);

    public bool IsMoodSaved => HasMoodSelected && _editorEntryId is > 0 && !_editorStale && !_moodDirty && !_noteDirty;

    public string MoodSavedStatus => IsMoodSaved ? AppStrings.TodayMoodSaved : string.Empty;
    public bool MoodSaveFailed
    {
        get => _moodSaveFailed;
        private set => SetProperty(ref _moodSaveFailed, value);
    }

    public string MoodSaveFailedText => AppStrings.JournalSaveFailed;

    private IReadOnlyList<JournalDayChip> _weekDays = [];
    public IReadOnlyList<JournalDayChip> WeekDays
    {
        get => _weekDays;
        private set => SetProperty(ref _weekDays, value);
    }

    public ObservableCollection<JournalActivityChip> ActivityChips { get; }

    public ICommand OpenOverviewCommand { get; }
    public ICommand ToggleThoughtRecordsCommand { get; }
    public ICommand LoadMoreThoughtRecordsCommand { get; }
    public ICommand RetryThoughtRecordsCheckCommand { get; }
    public ObservableCollection<JournalThoughtRecord> ThoughtRecords { get; } = [];
    public string ThoughtRecordsTitle => AppStrings.JournalThoughtRecords;
    public string MoreThoughtRecordsText => AppStrings.JournalMoreThoughtRecords;
    public string ThoughtRecordsGlyph => ThoughtRecordsExpanded ? "ExpandLess" : "ExpandMore";
    public bool HasThoughtRecords => _hasThoughtRecords;
    public bool ThoughtRecordsExpanded => _thoughtRecordsExpanded;
    public bool HasMoreThoughtRecords => _hasMoreThoughtRecords;
    public bool ThoughtRecordsLoadFailed => _thoughtRecordsLoadFailed;
    public bool ThoughtRecordsCheckFailed => _thoughtRecordsCheckFailed;
    public ICommand OpenTimelineCommand { get; }

    public ICommand SelectSlotCommand { get; }
    public ICommand FlushNoteCommand { get; }
    public ICommand ReloadCommand { get; }
    public ICommand RetryEditorLoadCommand { get; }
    public ICommand ShowFactorsCommand { get; }
    public ICommand OpenLowMoodBreathCommand { get; }
    public ICommand OpenLowMoodAnchorsCommand { get; }
    public ICommand OpenLowMoodHelpCommand { get; }
    public ICommand RecordMoodCommand { get; }
    public ICommand ToggleFactorCommand { get; }
    public ICommand SelectDayCommand { get; }

    private int _selectedMoodLevel;
    public int SelectedMoodLevel
    {
        get => _selectedMoodLevel;
        private set
        {
            if (SetProperty(ref _selectedMoodLevel, value))
            {
                NotifyLowMoodSupport();
                OnPropertyChanged(nameof(HasMoodSelected));
                OnPropertyChanged(nameof(ShowNoteEditor));
                NotifyEmptyState();
            }
        }
    }

    public bool HasMoodSelected => SelectedMoodLevel is >= 1 and <= 5;
    public bool IsEditorReady => !_editorStale && !_isEditorLoading && !_editorLoadFailed;
    public bool IsEditorLoading => _isEditorLoading;
    public bool IsEditorLoadFailed => _editorLoadFailed;
    public bool ShowNoteEditor => HasMoodSelected;
    private JournalLowMoodSupportKind LowMoodSupport => IsEditorReady
        ? JournalLowMoodSupport.For(_editorDay == DateOnly.FromDateTime(DateTime.Today), SelectedMoodLevel, _noteLooksLikeCrisis)
        : JournalLowMoodSupportKind.None;

    public bool ShowLowMoodSupport => LowMoodSupport != JournalLowMoodSupportKind.None;
    public bool ShowLowMoodPractices => LowMoodSupport == JournalLowMoodSupportKind.PracticesAndHelp;

    /// <summary>In a crisis the card suggests nothing: it says what the crisis prompt says and leads only to help.</summary>
    public string LowMoodBody =>
        LowMoodSupport == JournalLowMoodSupportKind.HelpOnly ? AppStrings.JournalCrisisPromptBody : AppStrings.JournalLowMoodBody;

    private string _journalNote = string.Empty;
    public string JournalNote
    {
        get => _journalNote;
        set
        {
            if (!SetProperty(ref _journalNote, value))
            {
                return;
            }

            SyncActivityChips();
            if (!_suppressNoteAutosave)
            {
                Interlocked.Increment(ref _noteRevision);
                _noteDirty = true;
                NotifyMoodSaveStatus();
                ScheduleNoteAutosave();
            }
        }
    }

    protected override void RefreshLocalizedProperties()
    {
        Notify(
            nameof(PageTitle),
            nameof(ThoughtRecordsTitle),
            nameof(MoreThoughtRecordsText),
            nameof(NotePlaceholder),
            nameof(LowMoodTitle),
            nameof(LowMoodBody),
            nameof(LowMoodBreathText),
            nameof(LowMoodAnchorsText),
            nameof(LowMoodHelpText),
            nameof(OpenOverviewLabel),
            nameof(OpenTimelineLabel),
            nameof(EarlierWeeksText),
            nameof(SlotMorningLabel),
            nameof(SlotEveningLabel),
            nameof(DayHeaderText),
            nameof(MoodSavedStatus),
            nameof(MoodSaveFailedText),
            nameof(HasMoodSelected),
            nameof(ShowNoteEditor),
            nameof(PromptText),
            nameof(EmptyTitle),
            nameof(EmptyBody),
            nameof(EmptyPrivacy),
            nameof(FactorsShowText),
            nameof(EditorLoadingText),
            nameof(EditorLoadFailedText),
            nameof(EditorRetryText),
            nameof(WeekSummaryText));
        foreach (JournalActivityChip chip in ActivityChips)
        {
            chip.Label = JournalNoteFactors.GetLabel(chip.Key);
        }


        NotifySlots();
        string languageKey = AppStrings.Language;
        if (!string.Equals(_loadedLanguageKey, languageKey, StringComparison.Ordinal))
        {
            _loadedLanguageKey = languageKey;
            LoadAsync(keepCurrentEditorReady: true).FireAndForget();
        }
    }

    /// <summary>
    /// On every appearing. Without a day asked for by another page the journal opens on today and the current slot again: a past day
    /// left open in the card read as today's check-in when the person came back, and the face tapped then went to that day.
    /// </summary>
    public async Task ReloadAsync()
    {
        try
        {
            await FlushPendingNoteSaveAsync();
        }
        catch (Exception error) when (MoodSaveFailed)
        {
            // The target belongs to another editor. Keep it queued until the current draft is safe.
            BestEffort.Report(error);
            await RefreshThoughtRecordsAsync();
            return;
        }

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var target = _editorContext.ConsumePendingTarget();
        DateOnly day = target?.Day ?? today;
        // The slot stays when the day does (a check-in of today the person was on); back to today it is the current one.
        JournalCheckInSlot slot = day == _editorDay || day != today ? _editorSlot : CurrentSlot();
        // The week ends today unless the day asked for lies before it; then it ends on that day.
        _weekStripEnd = day >= today.AddDays(-6) ? today : day;
        MoveEditor(day, slot, target?.EntryId);
        await Task.WhenAll(LoadAsync(), RefreshThoughtRecordsAsync());
    }

    private async Task RefreshThoughtRecordsAsync()
    {
        // Keep the editor instance alive when the user briefly leaves the journal with an open draft.
        if (ThoughtRecords.Any(record => record.IsEditing || record.HasDraft))
        {
            return;
        }

        int generation = ++_thoughtRecordGeneration;
        _thoughtRecordOffset = 0;
        _thoughtRecordsExpanded = false;
        _hasMoreThoughtRecords = false;
        _thoughtRecordsLoadFailed = false;
        ThoughtRecords.Clear();
        Notify(nameof(ThoughtRecordsExpanded), nameof(ThoughtRecordsGlyph), nameof(HasMoreThoughtRecords), nameof(ThoughtRecordsLoadFailed));
        try
        {
            var saved = await _journalMoodLoader.LoadSavedThoughtRecordsAsync(1);
            if (generation == _thoughtRecordGeneration)
            {
                SetProperty(ref _hasThoughtRecords, saved.Count > 0, nameof(HasThoughtRecords));
                SetProperty(ref _thoughtRecordsCheckFailed, false, nameof(ThoughtRecordsCheckFailed));
            }
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
            if (generation == _thoughtRecordGeneration)
            {
                SetProperty(ref _thoughtRecordsCheckFailed, true, nameof(ThoughtRecordsCheckFailed));
            }
        }
    }

    private async Task ToggleThoughtRecordsAsync()
    {
        SetProperty(ref _thoughtRecordsExpanded, !ThoughtRecordsExpanded, nameof(ThoughtRecordsExpanded));
        OnPropertyChanged(nameof(ThoughtRecordsGlyph));
        if (ThoughtRecordsExpanded && _thoughtRecordOffset == 0)
        {
            await LoadThoughtRecordsAsync();
        }
    }

    private async Task LoadThoughtRecordsAsync()
    {
        int generation = _thoughtRecordGeneration;
        int offset = _thoughtRecordOffset;
        try
        {
            var saved = await _journalMoodLoader.LoadSavedThoughtRecordsAsync(ThoughtRecordPageSize + 1, offset);
            var definition = await _techniqueCatalog.GetAsync(TechniqueId.ThoughtRecord);
            if (generation != _thoughtRecordGeneration || offset != _thoughtRecordOffset)
            {
                return;
            }

            foreach (var result in saved.Take(ThoughtRecordPageSize))
            {
                if (PracticeAnswers.ReadThoughtRecord(result.PayloadJson, definition.Entries ?? []) is { } reflection)
                {
                    ThoughtRecords.Add(new JournalThoughtRecord(result, reflection, OpenThoughtRecordFollowUp,
                        _journalMoodLoader.SaveThoughtRecordFollowUpAsync, CheckThoughtRecordFollowUpForCrisisAsync,
                        _navigationService.GoToThoughtRecordChatAsync));
                }
            }

            _thoughtRecordOffset += Math.Min(saved.Count, ThoughtRecordPageSize);
            SetProperty(ref _hasMoreThoughtRecords, saved.Count > ThoughtRecordPageSize, nameof(HasMoreThoughtRecords));
            SetProperty(ref _thoughtRecordsLoadFailed, false, nameof(ThoughtRecordsLoadFailed));
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
            if (generation == _thoughtRecordGeneration && offset == _thoughtRecordOffset)
            {
                SetProperty(ref _hasMoreThoughtRecords, false, nameof(HasMoreThoughtRecords));
                SetProperty(ref _thoughtRecordsLoadFailed, true, nameof(ThoughtRecordsLoadFailed));
            }
        }
    }

    private void OpenThoughtRecordFollowUp(JournalThoughtRecord record)
    {
        foreach (JournalThoughtRecord other in ThoughtRecords)
        {
            if (!ReferenceEquals(other, record))
            {
                other.CloseEditor();
            }
        }

        record.OpenEditor();
    }

    private Task CheckThoughtRecordFollowUpForCrisisAsync(string? eventNote, string? conclusion) =>
        _journalMoodLoader.NoteLooksLikeCrisis(eventNote) || _journalMoodLoader.NoteLooksLikeCrisis(conclusion)
            ? OfferCrisisHelpAsync()
            : Task.CompletedTask;

    private static JournalCheckInSlot CurrentSlot() =>
        MoodCheckInSlotPolicy.IsMorningLocalHour(DateTime.Now.Hour) ? JournalCheckInSlot.Morning : JournalCheckInSlot.Evening;

    /// <summary>Points the editor at another check-in; until it loads, the one on screen is not saved over it.</summary>
    private void MoveEditor(DateOnly day, JournalCheckInSlot slot, long? selectedEntryId = null)
    {
        if (day == _editorDay && slot == _editorSlot && selectedEntryId == _selectedTimelineEntryId)
        {
            return;
        }

        bool dayChanged = day != _editorDay;
        _editorDay = day;
        _editorSlot = slot;
        _selectedTimelineEntryId = selectedEntryId;
        _editorStale = true;
        if (dayChanged)
        {
            _morning = null;
            _evening = null;
        }
        OnPropertyChanged(nameof(IsEditorReady));
        OnPropertyChanged(nameof(DayHeaderText));
        Notify(nameof(PromptText), nameof(NotePlaceholder), nameof(ShowPrompt));
        NotifyMoodSaveStatus();
        if (dayChanged)
        {
            NotifySlots();
        }
        NotifyLowMoodSupport();
        CancelNoteAutosave();
    }

    internal bool ShouldFlushBeforeTabSwitch => HasPendingNoteSave && !MoodSaveFailed;

    private bool HasPendingNoteSave => (_noteDirty || _moodDirty) && HasMoodSelected && !_editorStale;

    public async Task FlushPendingNoteSaveAsync(bool reload = false)
    {
        CancelNoteAutosave();
        while (HasPendingNoteSave)
        {
            long revision = Volatile.Read(ref _noteRevision);
            await SaveMoodAsync(reload);
            if (revision == Volatile.Read(ref _noteRevision) && !_noteDirty && !_moodDirty)
            {
                return;
            }
        }
    }

    private async Task SelectDayAsync(DateOnly day)
    {
        await FlushPendingNoteSaveAsync();
        MoveEditor(day, _editorSlot);
        _factorsOpened = false;
        await LoadAsync();
    }

    private async Task SelectSlotAsync(JournalCheckInSlot slot)
    {
        if (_editorSlot == slot && _selectedTimelineEntryId is null)
        {
            return;
        }

        await FlushPendingNoteSaveAsync();
        MoveEditor(_editorDay, slot);
        _factorsOpened = false;
        NotifySlots();
        await LoadAsync();
    }

    /// <summary>Another month in the calendar; the open day stays open below until a day of that month is tapped.</summary>
    private void NotifySlots() =>
        Notify(nameof(IsMorningSelected), nameof(IsEveningSelected), nameof(HasMorning), nameof(HasEvening), nameof(IsMorningEmpty),
            nameof(IsEveningEmpty), nameof(MorningTileLevel), nameof(EveningTileLevel), nameof(MorningMoodLevel), nameof(EveningMoodLevel),
            nameof(MorningIcon), nameof(EveningIcon), nameof(MorningSubtitle), nameof(EveningSubtitle), nameof(MorningDescription),
            nameof(EveningDescription));

    private void NotifyEmptyState() => Notify(nameof(ShowEmptyState), nameof(ShowCalendar), nameof(ShowEarlierWeeks));

    private void NotifyFactors() => Notify(nameof(ShowFactors), nameof(ShowFactorsLink));

    private void NotifyLowMoodSupport() =>
        Notify(nameof(ShowLowMoodSupport), nameof(ShowLowMoodPractices), nameof(LowMoodBody));

    private void SyncActivityChips()
    {
        foreach (JournalActivityChip chip in ActivityChips)
        {
            chip.IsActive = JournalNoteFactors.HasFactor(JournalNote, chip.Key);
        }

        NotifyFactors();
    }

    private void CancelNoteAutosave()
    {
        CancellationTokenSource? previous = Interlocked.Exchange(ref _noteSaveCts, null);
        previous?.Cancel();
        previous?.Dispose();
    }

    private void ScheduleNoteAutosave()
    {
        if (!HasMoodSelected)
        {
            return;
        }

        CancellationTokenSource next = new();
        CancellationTokenSource? previous = Interlocked.Exchange(ref _noteSaveCts, next);
        previous?.Cancel();
        previous?.Dispose();
        SaveNoteDebouncedAsync(next.Token).FireAndForget();
    }

    private async Task SaveNoteDebouncedAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(800, token);
            await SaveMoodAsync(reload: true);
        }
        catch (OperationCanceledException)
        {
            // Newer edit or explicit flush superseded this save.
        }
    }

    private async Task LoadAsync(bool keepCurrentEditorReady = false)
    {
        int generation = Interlocked.Increment(ref _loadGeneration);
        long noteRevision = Volatile.Read(ref _noteRevision);
        long moodRevision = Volatile.Read(ref _moodRevision);
        bool hasPendingNoteAtStart = _noteDirty;
        bool hasPendingMoodAtStart = _moodDirty;
        bool keepReady = keepCurrentEditorReady && IsEditorReady;
        if (!keepReady)
        {
            _isEditorLoading = true;
            _editorLoadFailed = false;
            Notify(nameof(IsEditorLoading), nameof(IsEditorLoadFailed), nameof(IsEditorReady));
            NotifyLowMoodSupport();
        }
        try
        {
            JournalMoodSnapshot snapshot = await _journalMoodLoader.LoadAsync(
                rangeDays: 7,
                filterDay: null,
                editorDay: _editorDay,
                weekStripEnd: _weekStripEnd,
                editorSlot: _editorSlot,
                calendarScale: JournalCalendarScale.Week,
                selectedEntryId: _selectedTimelineEntryId);
            await Dispatcher.RunAsync(() =>
            {
                if (generation == Volatile.Read(ref _loadGeneration))
                {
                    if (noteRevision == Volatile.Read(ref _noteRevision)
                        && moodRevision == Volatile.Read(ref _moodRevision)
                        && !hasPendingNoteAtStart
                        && !hasPendingMoodAtStart
                        && !_noteDirty
                        && !_moodDirty)
                    {
                        ApplySnapshot(snapshot);
                    }

                    if (!keepReady)
                    {
                        _isEditorLoading = false;
                        _editorLoadFailed = false;
                        Notify(nameof(IsEditorLoading), nameof(IsEditorLoadFailed), nameof(IsEditorReady));
                        NotifyLowMoodSupport();
                    }
                }
            });
        }
        catch (Exception bestEffortError)
        {
            if (!keepReady)
            {
                await Dispatcher.RunAsync(() =>
                {
                    if (generation == Volatile.Read(ref _loadGeneration))
                    {
                        _isEditorLoading = false;
                        _editorLoadFailed = true;
                        Notify(nameof(IsEditorLoading), nameof(IsEditorLoadFailed), nameof(IsEditorReady));
                        NotifyLowMoodSupport();
                    }
                });
            }

            // Journal content is optional; empty state still works.
            BestEffort.Report(bestEffortError);
        }
    }

    private void ApplySnapshot(JournalMoodSnapshot snapshot)
    {
        CancelNoteAutosave();
        _noteDirty = false;
        _moodDirty = false;
        MoodSaveFailed = false;
        WeekDays = snapshot.WeekDays;
        _weekStripEnd = snapshot.WeekStripEnd;
        _editorEntryId = snapshot.EditorEntryId;
        _editorDay = snapshot.EditorDay;
        _editorSlot = snapshot.EditorSlot;
        _editorStale = false;
        OnPropertyChanged(nameof(IsEditorReady));
        _morning = snapshot.Morning;
        _evening = snapshot.Evening;
        NotifySlots();
        _noteLooksLikeCrisis = snapshot.EditorNoteLooksLikeCrisis;
        SelectedMoodLevel = snapshot.SelectedMoodLevel;
        _suppressNoteAutosave = true;
        try
        {
            JournalNote = snapshot.EditorNote ?? string.Empty;
        }
        finally
        {
            _suppressNoteAutosave = false;
        }

        _weekStats = snapshot.Stats;
        OnThisDayText = snapshot.OnThisDayLastYearText ?? string.Empty;
        _hasEarlierEntries = snapshot.HasEarlierEntries;

        Notify(nameof(HasWeekStats), nameof(WeekSummaryText), nameof(PromptText), nameof(NotePlaceholder));
        NotifyEmptyState();
        OnPropertyChanged(nameof(DayHeaderText));
        Notify(nameof(ShowPrompt), nameof(NotePlaceholder));
        NotifyLowMoodSupport();
        OnPropertyChanged(nameof(ShowNoteEditor));
        NotifyMoodSaveStatus();
    }

    private async Task SaveMoodAsync(bool reload = true)
    {
        if (SelectedMoodLevel is < 1 or > 5 || _editorStale)
        {
            return;
        }

        int moodLevel = SelectedMoodLevel;
        long noteRevision = Volatile.Read(ref _noteRevision);
        string? note = string.IsNullOrWhiteSpace(JournalNote) ? null : JournalNote.Trim();
        DateOnly day = _editorDay;
        JournalCheckInSlot slot = _editorSlot;

        _noteLooksLikeCrisis = _journalMoodLoader.NoteLooksLikeCrisis(note);
        NotifyLowMoodSupport();
        Task offerHelp = Task.CompletedTask;
        if (_noteLooksLikeCrisis && !string.Equals(note, _crisisOfferedForNote, StringComparison.Ordinal))
        {
            _crisisOfferedForNote = note;
            offerHelp = OfferNoteCrisisHelpAsync(note);
        }

        try
        {
            await _moodSaveGate.WaitAsync();
            try
            {
                // A newer note may have arrived while this save waited behind an earlier write.
                if (!IsCurrentMoodSave(moodLevel, noteRevision, day, slot))
                {
                    return;
                }

                if (!_moodDirty && _editorEntryId is long entryId)
                {
                    await _journalMoodLoader.SaveNoteAsync(entryId, note);
                }
                else
                {
                    long savedEntryId = await _journalMoodLoader.SaveMoodAsync(moodLevel, note, _editorEntryId, day, slot);
                    if (day == _editorDay && slot == _editorSlot && !_editorStale && _editorEntryId is null)
                    {
                        _editorEntryId = savedEntryId;
                    }
                }
            }
            finally
            {
                _moodSaveGate.Release();
            }

            if (!IsCurrentMoodSave(moodLevel, noteRevision, day, slot))
            {
                return;
            }

            _noteDirty = false;
            _moodDirty = false;
            MoodSaveFailed = false;
            NotifyMoodSaveStatus();
            if (reload)
            {
                await LoadAsync(keepCurrentEditorReady: true);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            if (IsCurrentMoodSave(moodLevel, noteRevision, day, slot))
            {
                MoodSaveFailed = true;
            }
            throw;
        }
        finally
        {
            await offerHelp;
        }
    }

    private async Task OfferNoteCrisisHelpAsync(string? note)
    {
        try
        {
            await OfferCrisisHelpAsync();
        }
        catch (Exception ex)
        {
            if (string.Equals(note, _crisisOfferedForNote, StringComparison.Ordinal))
            {
                _crisisOfferedForNote = null;
            }

            BestEffort.Report(ex);
        }
    }

    private void NotifyMoodSaveStatus() => Notify(nameof(IsMoodSaved), nameof(MoodSavedStatus));

    private bool IsCurrentMoodSave(
        int moodLevel,
        long noteRevision,
        DateOnly day,
        JournalCheckInSlot slot) =>
        noteRevision == Volatile.Read(ref _noteRevision)
        && moodLevel == SelectedMoodLevel
        && day == _editorDay
        && slot == _editorSlot
        && !_editorStale;

    private async Task OfferCrisisHelpAsync()
    {
        bool open = await _dialogService.AskAsync(
            AppStrings.JournalCrisisPromptTitle,
            AppStrings.JournalCrisisPromptBody,
            AppStrings.JournalCrisisPromptAccept,
            AppStrings.JournalCrisisPromptDecline);
        if (open)
        {
            await _navigationService.GoToCrisisHubAsync();
        }
    }
}

public sealed class JournalThoughtRecord : INotifyPropertyChanged
{
    private readonly long _id;
    private readonly Func<long, string?, string?, Task<bool>> _save;
    private readonly Func<string?, string?, Task> _offerCrisisHelp;
    private string? _savedEvent;
    private string? _savedConclusion;
    private bool _isEditing;
    private bool _isSaving;
    private bool _saveFailed;

    public JournalThoughtRecord(SessionResultDTO result, ThoughtRecordReflection reflection, Action<JournalThoughtRecord> open,
        Func<long, string?, string?, Task<bool>> save, Func<string?, string?, Task> offerCrisisHelp,
        Func<CompanionInput.ThoughtRecord, Task> discuss)
    {
        _id = result.SessionResultId;
        _save = save;
        _offerCrisisHelp = offerCrisisHelp;
        _savedEvent = FollowUpEvent = result.FollowUpEvent;
        _savedConclusion = FollowUpConclusion = result.FollowUpConclusion;
        DateText = result.CompletedAt.ToLocalTime().ToString("d");
        Situation = reflection.Situation;
        Conclusion = reflection.Conclusion;
        OpenCommand = new Command(() => open(this));
        SaveCommand = new AsyncCommand(SaveAsync);
        CancelCommand = new Command(Cancel);
        DiscussCommand = new AsyncCommand(() => CanDiscuss
            ? discuss(new CompanionInput.ThoughtRecord(Situation, Conclusion, _savedEvent, _savedConclusion))
            : Task.CompletedTask);
    }

    public string DateText { get; }
    public string Situation { get; }
    public string Conclusion { get; }
    public string? FollowUpEvent { get; set; }
    public string? FollowUpConclusion { get; set; }
    public bool IsEditing => _isEditing;
    public bool IsCollapsed => !IsEditing;
    public bool CanDiscuss => IsCollapsed && !_isSaving && !HasDraft && AppLanguages.HasChat(AppStrings.Language);
    public bool CanEdit => !_isSaving;
    internal bool HasDraft => FollowUpEvent != _savedEvent || FollowUpConclusion != _savedConclusion;
    public bool SaveFailed => _saveFailed;
    public string OpenText => _savedEvent is null && _savedConclusion is null
        ? AppStrings.ThoughtRecordAddFollowUp
        : AppStrings.ThoughtRecordViewFollowUp;
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand DiscussCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void OpenEditor() => SetEditing(true);
    internal void CloseEditor() => SetEditing(false);

    private void SetEditing(bool editing)
    {
        if (_isEditing != editing)
        {
            _isEditing = editing;
            Notify(nameof(IsEditing), nameof(IsCollapsed), nameof(CanDiscuss));
        }
    }

    private void Cancel()
    {
        FollowUpEvent = _savedEvent;
        FollowUpConclusion = _savedConclusion;
        SetSaveFailed(false);
        Notify(nameof(FollowUpEvent), nameof(FollowUpConclusion));
        CloseEditor();
        Notify(nameof(CanDiscuss));
    }

    private async Task SaveAsync()
    {
        string? eventNote = string.IsNullOrWhiteSpace(FollowUpEvent) ? null : FollowUpEvent.Trim();
        string? conclusion = string.IsNullOrWhiteSpace(FollowUpConclusion) ? null : FollowUpConclusion.Trim();
        if (eventNote == _savedEvent && conclusion == _savedConclusion)
        {
            Cancel();
            return;
        }

        _isSaving = true;
        Notify(nameof(CanEdit));
        try
        {
            bool saved = await _save(_id, eventNote, conclusion);
            SetSaveFailed(!saved);
            if (saved)
            {
                _savedEvent = eventNote;
                _savedConclusion = conclusion;
                Notify(nameof(OpenText));
                Cancel();
            }
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
            SetSaveFailed(true);
        }
        finally
        {
            _isSaving = false;
            Notify(nameof(CanEdit), nameof(CanDiscuss));
            await _offerCrisisHelp(eventNote, conclusion);
        }
    }

    private void SetSaveFailed(bool failed)
    {
        _saveFailed = failed;
        Notify(nameof(SaveFailed));
    }

    private void Notify(params string[] properties)
    {
        foreach (string property in properties)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}
