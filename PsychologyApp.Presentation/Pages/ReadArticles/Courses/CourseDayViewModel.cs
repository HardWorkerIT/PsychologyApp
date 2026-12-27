using System.Windows.Input;
using PsychologyApp.Application.Articles;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.ViewModels;
using PsychologyApp.Presentation.Widgets.ArticleBlocks;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Courses;

/// <summary>One day of a course: the reading, the task until tomorrow, a question to answer in one's own words, and closing the day.</summary>
public sealed class CourseDayViewModel : BaseViewModel
{
    private readonly INavigationService _navigation;
    private readonly IReadingService _reading;
    private readonly IDialogService _dialogs;
    private readonly IDatabaseReadySignal _databaseReady;
    private readonly string _courseId;
    private readonly int _day;
    private readonly ReadAloud _readAloud;
    private IReadOnlyList<ArticleBlockItem> _blocks = [];
    private IReadOnlyList<string> _spoken = [];
    private string _title = string.Empty;
    private string _caption = string.Empty;
    private string _question = string.Empty;
    private string _reflection = string.Empty;
    private bool _isDone;
    private bool _isOpen;
    private bool _busy;
    private bool _isLoadFailed;
    private int _stateLoadVersion;

    private readonly IUiHaptics _haptics;

    public CourseDayViewModel(
        INavigationService navigation,
        IReadingService reading,
        IDialogService dialogs,
        IDatabaseReadySignal databaseReady,
        string courseId,
        int day,
        IUiHaptics haptics,
        IReadAloudSpeech speech)
    {
        _haptics = haptics;
        _readAloud = new ReadAloud(speech);
        BindNavigation(navigation);
        _navigation = navigation;
        _reading = reading;
        _dialogs = dialogs;
        _databaseReady = databaseReady;
        _courseId = courseId;
        _day = day;
        RetryLoadCommand = new AsyncCommand(async () =>
        {
            _databaseReady.RequestRetry();
            await RefreshStateAsync();
        });
        BackCommand = new AsyncCommand(ConfirmBackAsync);
        CompleteCommand = new AsyncCommand(CompleteAsync);
        // This command must remain executable during speech so the same control can stop playback.
        ListenCommand = new Command(() => _readAloud.ToggleAsync(_spoken).FireAndForget());
        _readAloud.Changed += () => Dispatcher.RunAsync(() => Notify(
            nameof(ListenText), nameof(ListenIcon), nameof(ListenError), nameof(HasListenError))).FireAndForget();
        Load();
        RefreshStateAsync().FireAndForget();
    }

    public ICommand RetryLoadCommand { get; }
    public bool IsLoadFailed
    {
        get => _isLoadFailed;
        private set => SetProperty(ref _isLoadFailed, value);
    }
    public string LoadFailedText => AppStrings.LoadFailed;
    public string RetryText => AppStrings.RetryQuestion;

    public ICommand BackCommand { get; }
    public ICommand CompleteCommand { get; }
    public ICommand ListenCommand { get; }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    public string Caption
    {
        get => _caption;
        private set => SetProperty(ref _caption, value);
    }

    public string Question
    {
        get => _question;
        private set => SetProperty(ref _question, value);
    }

    public IReadOnlyList<ArticleBlockItem> Blocks
    {
        get => _blocks;
        private set => SetProperty(ref _blocks, value);
    }

    /// <summary>The person's own words. Kept on the device only; never in a log or a report.</summary>
    public string Reflection
    {
        get => _reflection;
        set => SetProperty(ref _reflection, value);
    }

    public string ReflectionPlaceholder => AppStrings.CourseReflectionPlaceholder;
    public string CompleteText => AppStrings.CourseCompleteDay;
    public string DoneText => AppStrings.CourseDayDone;
    public string ListenText => _readAloud.IsSpeaking ? AppStrings.ArticleStopListening : AppStrings.ArticleListen;
    public string ListenIcon => _readAloud.IsSpeaking ? "StopCircle" : "VolumeUp";
    public string? ListenError => _readAloud.HasError ? AppStrings.ArticleListenUnavailable : null;
    public bool HasListenError => _readAloud.HasError;

    public bool IsDayDone
    {
        get => _isDone;
        private set
        {
            if (SetProperty(ref _isDone, value))
            {
                Notify(nameof(CanComplete), nameof(CanWrite));
            }
        }
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (SetProperty(ref _isOpen, value))
            {
                Notify(nameof(CanComplete), nameof(CanWrite));
            }
        }
    }

    public bool CanComplete => IsOpen && !IsDayDone;
    public bool CanWrite => CanComplete && !_busy;

    public void StopListening() => _readAloud.Stop();

    private async Task ConfirmBackAsync()
    {
        if (_busy)
        {
            return;
        }

        if (!CanWrite || string.IsNullOrWhiteSpace(Reflection)
            || await _dialogs.AskSheetAsync(AppStrings.CourseDiscardReflectionTitle, AppStrings.CourseDiscardReflectionBody,
                AppStrings.ChatDiscardDraftAccept, AppStrings.Cancel, isDestructive: true))
        {
            await _navigation.GoBackAsync();
        }
    }

    private void Load()
    {
        if (ArticleContent.FindCourse(_courseId, AppStrings.Language) is not { } course || _day < 1 || _day > course.Days.Count)
        {
            return;
        }

        CourseDay day = course.Days[_day - 1];
        Title = day.Title;
        Caption = $"{course.Title} · {AppStrings.CourseDayLabel(_day)}";
        Question = day.Reflection;
        IReadOnlyList<ArticleBlock> blocks = [.. day.Blocks, new ArticleBlock(ArticleBlockKind.Task, day.Task)];
        Blocks = ArticleBlockItems.Build(blocks, _navigation, _haptics);
        _spoken = ArticleSpeech.Parts(day.Title, blocks);
    }

    internal async Task RefreshStateAsync()
    {
        int version = Interlocked.Increment(ref _stateLoadVersion);
        try
        {
            IsLoadFailed = false;
            await _databaseReady.WaitAsync();
            CourseProgress? progress = (await _reading.GetAsync()).Course(_courseId);
            CourseDayRecord? record = progress?.Days.FirstOrDefault(entry => entry.Day == _day);
            CourseDayState state = _reading.StateOf(_day, progress);
            await Dispatcher.RunAsync(() =>
            {
                if (version != Volatile.Read(ref _stateLoadVersion) || _busy)
                {
                    return;
                }

                IsDayDone = state == CourseDayState.Done;
                IsOpen = state is CourseDayState.Open or CourseDayState.Done;
                if (record?.Reflection is { } words)
                {
                    Reflection = words;
                }
            });
        }
        catch (Exception error)
        {
            BestEffort.Report(error);
            await Dispatcher.RunAsync(() =>
            {
                if (version == Volatile.Read(ref _stateLoadVersion))
                {
                    IsLoadFailed = true;
                }
            });
        }
    }

    private async Task CompleteAsync()
    {
        if (_busy || !CanComplete)
        {
            return;
        }

        _busy = true;
        Interlocked.Increment(ref _stateLoadVersion);
        OnPropertyChanged(nameof(CanWrite));
        try
        {
            // Completion checks the reflection before opening the database and can start a new course itself.
            CourseDayOutcome outcome = await _reading.CompleteDayAsync(_courseId, _day, Reflection);
            switch (outcome)
            {
                case CourseDayOutcome.Crisis:
                    // What was written matters more than the course: help first, the day stays open.
                    await _navigation.GoToCrisisHubAsync();
                    break;

                case CourseDayOutcome.NotOpen:
                    await _dialogs.ShowAsync(null, AppStrings.CourseDayNotOpen);
                    break;

                default:
                    IsDayDone = true;
                    _haptics.Tick();
                    bool finished = await TryReadCourseFinishedAsync();
                    await _dialogs.ShowAsync(null, finished ? AppStrings.CourseAllDone : AppStrings.CourseDayClosed(_day));
                    await _navigation.GoBackAsync();
                    break;
            }
        }
        finally
        {
            _busy = false;
            OnPropertyChanged(nameof(CanWrite));
        }
    }

    private async Task<bool> TryReadCourseFinishedAsync()
    {
        try
        {
            return (await _reading.GetAsync()).Course(_courseId)?.FinishedUtc is not null;
        }
        catch (Exception readError)
        {
            // The day is already saved. The extra lookup only selects the confirmation text.
            BestEffort.Report(readError);
            return false;
        }
    }

    protected override void RefreshLocalizedProperties()
    {
        Load();
        Notify(nameof(ReflectionPlaceholder), nameof(CompleteText), nameof(DoneText), nameof(ListenText), nameof(ListenError));
    }
}
