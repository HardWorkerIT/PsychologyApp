using System.Windows.Input;
using PsychologyApp.Application.Articles;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.ViewModels;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Courses;

public sealed class CourseDayItem
{
    public required string NumberText { get; init; }
    public required string Title { get; init; }
    public required string StateText { get; init; }
    public required string Icon { get; init; }
    public required bool IsAvailable { get; init; }
    public required ICommand OpenCommand { get; init; }
}

/// <summary>A course: what it is, the measure at the start and the end, and the days with their state (done, open, tomorrow, later).</summary>
public sealed class CourseViewModel : BaseViewModel
{
    private readonly INavigationService _navigation;
    private readonly IReadingService _reading;
    private readonly IUserProgressService _progress;
    private readonly IDialogService _dialogs;
    private readonly IDatabaseReadySignal _databaseReady;
    private readonly string _courseId;
    private Course? _course;
    private CourseProgress? _state;
    private IReadOnlyList<CourseDayItem> _days = [];
    private string _measureText = string.Empty;
    private string _progressText = string.Empty;
    private string _primaryText = AppStrings.SkeletonLoadingLabel;
    private bool _canAct;
    private bool _hasRefreshed;
    private bool _isLoading = true;
    private bool _isLoadFailed;
    private string _loadedLanguageKey = AppStrings.Language;
    private int _refreshGeneration;

    public CourseViewModel(
        INavigationService navigation,
        IReadingService reading,
        IUserProgressService progress,
        IDialogService dialogs,
        IDatabaseReadySignal databaseReady,
        string courseId)
    {
        BindNavigation(navigation);
        _navigation = navigation;
        _reading = reading;
        _progress = progress;
        _dialogs = dialogs;
        _databaseReady = databaseReady;
        _courseId = courseId;
        BackCommand = new AsyncCommand(() => _navigation.GoBackAsync());
        ReloadCommand = new AsyncCommand(async () =>
        {
            _databaseReady.RequestRetry();
            await RefreshAsync();
        });
        PrimaryCommand = new AsyncCommand(StartOrContinueAsync);
        TakeTestCommand = new AsyncCommand(() => _course is { } course ? _navigation.GoToTestAsync(course.TestId) : Task.CompletedTask);
        ResetCommand = new AsyncCommand(ResetAsync);
        _course = ArticleContent.FindCourse(courseId, AppStrings.Language);
    }

    public ICommand BackCommand { get; }
    public ICommand ReloadCommand { get; }
    public ICommand PrimaryCommand { get; }
    public ICommand TakeTestCommand { get; }
    public ICommand ResetCommand { get; }

    public string Title => _course?.Title ?? string.Empty;
    public string Summary => _course?.Summary ?? string.Empty;
    public string Icon => _course?.Icon ?? "AutoStories";
    public string MeasureTitle => AppStrings.CourseMeasureTitle;
    public string MeasureHint => _course is { } course ? AppStrings.CourseMeasureHint(course.TestName) : string.Empty;
    public string TakeTestText => _course is { } course ? AppStrings.CourseTakeTest(course.TestName) : string.Empty;
    public string ResetText => AppStrings.CourseReset;
    public string LoadingText => AppStrings.SkeletonLoadingLabel;
    public string LoadFailedText => AppStrings.LoadFailed;
    public string RetryText => AppStrings.RetryQuestion;
    public bool IsStarted => _state is not null;

    public string MeasureText
    {
        get => _measureText;
        private set
        {
            if (SetProperty(ref _measureText, value))
            {
                OnPropertyChanged(nameof(HasMeasure));
            }
        }
    }

    public bool HasMeasure => MeasureText.Length > 0;

    public string CourseProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    public string PrimaryText
    {
        get => _primaryText;
        private set => SetProperty(ref _primaryText, value);
    }

    public bool CanAct
    {
        get => _canAct;
        private set => SetProperty(ref _canAct, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsLoadFailed
    {
        get => _isLoadFailed;
        private set => SetProperty(ref _isLoadFailed, value);
    }

    public IReadOnlyList<CourseDayItem> Days
    {
        get => _days;
        private set => SetProperty(ref _days, value);
    }

    /// <summary>Called whenever the page appears: a day closed on the day screen changes this one.</summary>
    public async Task RefreshAsync()
    {
        if (_course is not { } course)
        {
            IsLoadFailed = true;
            IsLoading = false;
            CanAct = false;
            PrimaryText = AppStrings.LoadFailed;
            return;
        }

        string languageKey = AppStrings.Language;
        int generation = Interlocked.Increment(ref _refreshGeneration);
        if (!_hasRefreshed)
        {
            IsLoadFailed = false;
            IsLoading = true;
            CanAct = false;
            PrimaryText = AppStrings.SkeletonLoadingLabel;
        }

        try
        {
            await _databaseReady.WaitAsync();
            ReadingState reading = await _reading.GetAsync();
            CourseProgress? state = reading.Course(course.Id);
            await Dispatcher.RunAsync(() =>
            {
                if (generation == Volatile.Read(ref _refreshGeneration)
                    && string.Equals(languageKey, AppStrings.Language, StringComparison.Ordinal))
                {
                    Apply(course, state);
                    _hasRefreshed = true;
                    _loadedLanguageKey = languageKey;
                    IsLoadFailed = false;
                    IsLoading = false;
                }
            });
            await RefreshMeasurementAsync(course, state, generation, languageKey);
        }
        catch (Exception loadError)
        {
            if (generation == Volatile.Read(ref _refreshGeneration))
            {
                BestEffort.Report(loadError);
                if (!_hasRefreshed)
                {
                    IsLoadFailed = true;
                    IsLoading = false;
                    PrimaryText = AppStrings.LoadFailed;
                }
            }
        }
    }

    private async Task RefreshMeasurementAsync(Course course, CourseProgress? state, int generation, string languageKey)
    {
        try
        {
            TestResultDTO? latest = await _progress.GetLatestScoredTestResultAsync(course.TestId);
            TestResultDTO? baseline = latest is not null && state is { } progress && latest.CompletedAt > progress.StartedUtc
                ? await _progress.GetLatestScoredTestResultAsync(course.TestId, progress.StartedUtc)
                : null;
            IReadOnlyList<TestResultDTO> measurements = latest is null ? []
                : baseline is null ? [latest] : [baseline, latest];
            CourseMeasurement measure = CourseMeasure.Of(measurements, state?.StartedUtc);

            await Dispatcher.RunAsync(() =>
            {
                if (generation != Volatile.Read(ref _refreshGeneration)
                    || !string.Equals(languageKey, AppStrings.Language, StringComparison.Ordinal))
                {
                    return;
                }

                MeasureText = measure switch
                {
                    { Before: { } before, Now: { } now } => AppStrings.CourseMeasureChange(course.TestName, before, now),
                    { Now: { } now } => AppStrings.CourseMeasureOnce(course.TestName, now),
                    _ => string.Empty
                };
            });
        }
        catch (Exception historyError)
        {
            BestEffort.Report(historyError);
        }
    }

    internal void RefreshDayAvailability()
    {
        if (_hasRefreshed && _course is { } course)
        {
            Apply(course, _state);
        }
    }

    private void Apply(Course course, CourseProgress? state)
    {
        if (_state?.StartedUtc != state?.StartedUtc)
        {
            MeasureText = string.Empty;
        }

        _state = state;

        int done = state?.Days.Count ?? 0;
        CourseProgressText = state is null ? AppStrings.ArticlesCourseMeta(course.Days.Count, course.Days.Max(day => day.Minutes)) : AppStrings.CourseProgress(done, course.Days.Count);
        int? next = CourseRules.NextDay(course, state);
        CourseDayState? nextState = next is { } day ? _reading.StateOf(day, state) : null;
        PrimaryText = state is null ? AppStrings.CourseStart
            : next is null ? AppStrings.CourseFinished
            : nextState == CourseDayState.Open ? AppStrings.CourseContinue(next.Value)
            : AppStrings.CourseDayTomorrow;
        CanAct = state is null || nextState == CourseDayState.Open;

        Days = course.Days.Select((day, index) =>
        {
            int number = index + 1;
            CourseDayState dayState = _reading.StateOf(number, state);
            bool available = dayState is CourseDayState.Done or CourseDayState.Open;
            return new CourseDayItem
            {
                NumberText = AppStrings.CourseDayLabel(number),
                Title = day.Title,
                StateText = dayState switch
                {
                    CourseDayState.Done => AppStrings.CourseDayDone,
                    CourseDayState.Open => AppStrings.ArticleMinutes(day.Minutes),
                    CourseDayState.Tomorrow => AppStrings.CourseDayTomorrow,
                    _ => AppStrings.CourseDayLocked
                },
                Icon = dayState switch
                {
                    CourseDayState.Done => "TaskAlt",
                    CourseDayState.Open => "AutoStories",
                    _ => "LockClock"
                },
                IsAvailable = available,
                OpenCommand = new AsyncCommand(() => available ? _navigation.GoToCourseDayAsync(course.Id, number) : Task.CompletedTask)
            };
        }).ToList();
        Notify(nameof(IsStarted));
    }

    private async Task StartOrContinueAsync()
    {
        if (_course is not { } course || !CanAct)
        {
            return;
        }

        if (_state is null)
        {
            await _reading.StartCourseAsync(course.Id);
        }

        await _navigation.GoToCourseDayAsync(course.Id, CourseRules.NextDay(course, _state) ?? 1);
    }

    private async Task ResetAsync()
    {
        if (_course is not { } course
            || !await _dialogs.AskAsync(course.Title, AppStrings.CourseResetConfirm, AppStrings.Yes, AppStrings.Cancel))
        {
            return;
        }

        await _reading.ResetCourseAsync(course.Id);
        await RefreshAsync();
    }

    protected override void RefreshLocalizedProperties()
    {
        string languageKey = AppStrings.Language;
        bool languageChanged = !string.Equals(_loadedLanguageKey, languageKey, StringComparison.Ordinal);
        if (languageChanged)
        {
            _loadedLanguageKey = languageKey;
            _course = ArticleContent.FindCourse(_courseId, languageKey);
            MeasureText = string.Empty;
        }

        Notify(nameof(Title), nameof(Summary), nameof(MeasureTitle), nameof(MeasureHint), nameof(TakeTestText), nameof(ResetText),
            nameof(LoadingText), nameof(LoadFailedText), nameof(RetryText));
        if (languageChanged && (_hasRefreshed || Volatile.Read(ref _refreshGeneration) > 0))
        {
            RefreshAsync().FireAndForget();
        }
    }
}
