using PsychologyApp.Presentation.Features.ReadArticles;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Courses;

public partial class CoursePage : ContentPage
{
    private readonly CourseViewModel _viewModel;
    private IDispatcherTimer? _dayTimer;
    private Window? _hostWindow;
    private DateOnly _shownDate;

    public CoursePage(ICourseViewModelFactory viewModelFactory, string courseId)
    {
        InitializeComponent();
        _viewModel = viewModelFactory.Create(this, courseId);
        BindingContext = _viewModel;
    }

    // A day closed on the day screen, or a test just taken, changes this one.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _shownDate = DateOnly.FromDateTime(DateTime.Now);
        _viewModel.RefreshAsync().FireAndForget();

        if (_dayTimer is null)
        {
            _dayTimer = Dispatcher.CreateTimer();
            _dayTimer.Interval = TimeSpan.FromSeconds(30);
            _dayTimer.Tick += OnDayTimerTick;
        }

        _dayTimer.Start();
        if (_hostWindow is null && Window is { } window)
        {
            _hostWindow = window;
            window.Activated += OnDayTimerTick;
        }
    }

    protected override void OnDisappearing()
    {
        _dayTimer?.Stop();
        if (_hostWindow is { } window)
        {
            window.Activated -= OnDayTimerTick;
            _hostWindow = null;
        }

        base.OnDisappearing();
    }

    private void OnDayTimerTick(object? sender, EventArgs e)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        if (today == _shownDate)
        {
            return;
        }

        _shownDate = today;
        _viewModel.RefreshDayAvailability();
    }
}
