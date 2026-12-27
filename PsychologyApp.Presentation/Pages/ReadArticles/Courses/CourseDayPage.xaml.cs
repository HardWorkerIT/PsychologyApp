using PsychologyApp.Presentation.Features.ReadArticles;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Courses;

public partial class CourseDayPage : ContentPage
{
    private readonly CourseDayViewModel _viewModel;
    private Window? _hostWindow;
    private IDispatcherTimer? _calendarTimer;
    private DateOnly? _observedDay;

    public CourseDayPage(ICourseDayViewModelFactory viewModelFactory, string courseId, int day)
    {
        InitializeComponent();
        _viewModel = viewModelFactory.Create(this, courseId, day);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _hostWindow = Window;
        if (_hostWindow is not null)
        {
            _hostWindow.Activated += OnCalendarTimeChanged;
        }

        OnCalendarTimeChanged(this, EventArgs.Empty);
    }

    protected override void OnDisappearing()
    {
        if (_hostWindow is not null)
        {
            _hostWindow.Activated -= OnCalendarTimeChanged;
            _hostWindow = null;
        }

        _calendarTimer?.Stop();
        base.OnDisappearing();
        _viewModel.StopListening();
    }

    private void OnCalendarTimeChanged(object? sender, EventArgs args)
    {
        DateTime now = DateTime.Now;
        DateOnly today = DateOnly.FromDateTime(now);
        if (_observedDay is { } previous && previous != today)
        {
            _viewModel.RefreshStateAsync().FireAndForget();
        }

        _observedDay = today;
        if (_calendarTimer is null)
        {
            _calendarTimer = Dispatcher.CreateTimer();
            _calendarTimer.IsRepeating = false;
            _calendarTimer.Tick += OnCalendarTimeChanged;
        }

        _calendarTimer.Stop();
        _calendarTimer.Interval = now.Date.AddDays(1).ToUniversalTime() - now.ToUniversalTime() + TimeSpan.FromSeconds(1);
        _calendarTimer.Start();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.BackCommand.CanExecute(null))
        {
            _viewModel.BackCommand.Execute(null);
        }

        return true;
    }
}
