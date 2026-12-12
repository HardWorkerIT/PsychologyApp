using PsychologyApp.Presentation.Shared.Services.Preferences;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Lib.Navigation;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Features.ManageJournal;
using PsychologyApp.Presentation.Shared.Common.Diagnostics;

namespace PsychologyApp.Presentation.App;

public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services, GlobalExceptionHandler exceptionHandler)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        PerfTrace.Event("App constructor entered");
        _services = services;
        long componentStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        InitializeComponent();
        PerfTrace.Measure("App.InitializeComponent", componentStarted);
        componentStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        UserPreferences.ApplyAll();
        PerfTrace.Measure("UserPreferences.ApplyAll", componentStarted);
        exceptionHandler.Attach();
        PerfTrace.Measure("App constructor", started);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        PerfTrace.Event("App.CreateWindow entered");
        long shellStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        AppShell shell = _services.GetRequiredService<AppShell>();
        PerfTrace.Measure("AppShell resolved", shellStarted);
        IShellTabNavigator tabNavigator = _services.GetRequiredService<IShellTabNavigator>();
        IUserPreferencesStore preferences = _services.GetRequiredService<IUserPreferencesStore>();
        PracticeReminderTapHandler.Configure(tabNavigator, preferences);
        QuoteReminderTapHandler.Configure(tabNavigator);
        MoodReminderTapHandler.Configure(tabNavigator, preferences);
        ChatReminderTapHandler.Configure(tabNavigator);
        MoodWidgetTapHandler.Configure(
            tabNavigator,
            _services.GetRequiredService<JournalMoodLoader>(),
            _services.GetRequiredService<IDatabaseReadySignal>());
        SharedExportFile exportFile = _services.GetRequiredService<SharedExportFile>();
        Task.Run(exportFile.ResumeCleanup).FireAndForget();
#if DEBUG
        Shared.Common.Infrastructure.DemoDataImporter.TryImportAsync(_services, _services.GetRequiredService<Shared.Common.Infrastructure.IAppFileSystem>()).FireAndForget();
#endif
        Window window = new(shell);
        window.ModalPopped += shell.OnModalPopped;
        PerfTrace.Measure("App.CreateWindow", started);
        return window;
    }

    protected override void OnResume()
    {
        base.OnResume();
        ReduceMotion.Refresh();
        GuardAfterInitialLockAsync().FireAndForget();
        _services.GetRequiredService<IPracticeReminderCoordinator>().SyncAsync().FireAndForget();
        _services.GetRequiredService<IQuoteReminderCoordinator>().SyncAsync().FireAndForget();
        _services.GetRequiredService<IMoodReminderCoordinator>().SyncAsync().FireAndForget();
        _services.GetRequiredService<IChatReminderCoordinator>().SyncAsync().FireAndForget();
    }

    private async Task GuardAfterInitialLockAsync()
    {
        AppShell shell = _services.GetRequiredService<AppShell>();
        await shell.InitialLockCompleted;
        await _services.GetRequiredService<Features.ManageProfile.AppLockCoordinator>().GuardAsync();
    }

    // A check-in made in the app (journal, after a practice, from the widget) moves today's mood reminder to tomorrow.
    protected override void OnSleep()
    {
        base.OnSleep();
        _services.GetRequiredService<Features.ManageProfile.AppLockCoordinator>().OnLeft();
        _services.GetRequiredService<IMoodReminderCoordinator>().RescheduleAsync().FireAndForget();
#if ANDROID
        // The widget's texts follow the app language; a switch made in this session reaches it here.
        Platforms.Android.MoodWidgetProvider.Refresh(Platform.AppContext);
#endif
    }
}
