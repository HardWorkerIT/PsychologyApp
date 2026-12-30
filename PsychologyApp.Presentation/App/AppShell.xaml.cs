using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using PsychologyApp.Presentation.Shared.Common.Diagnostics;
using CommunityToolkit.Maui.Behaviors;
using CommunityToolkit.Maui.Core;
using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Common.Localization;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Pages.RunTests.TestsList;
using PsychologyApp.Presentation.Pages.ManageJournal.Journal;
using PsychologyApp.Presentation.App.Routes;
using PsychologyApp.Presentation.Features.RunTechniqueSession;

namespace PsychologyApp.Presentation.App;

public partial class AppShell : Shell, PsychologyApp.Presentation.Features.ManageProfile.IPersonalDataEraseLifecycle
{
    public ShellContent PracticeShellTab => PracticeTab;
    public ShellContent TestsTab => DetectorTab;
    public ShellContent ChatShellTab => ChatTab;
    public ShellContent JournalShellTab => JournalTab;

    private static readonly string[] TabRoutes =
    [
        "PracticeTab",
        "ChatTab",
        "TestsTab",
        "JournalTab"
    ];

    private readonly IPageFactory _pageFactory;
    private readonly IShellStartupCoordinator _startupCoordinator;
    private readonly Func<IPracticeReminderCoordinator> _practiceReminderCoordinator;
    private readonly Func<IQuoteReminderCoordinator> _quoteReminderCoordinator;
    private readonly Func<IMoodReminderCoordinator> _moodReminderCoordinator;
    private readonly Func<IChatReminderCoordinator> _chatReminderCoordinator;
    private readonly ILogger<AppShell> _logger;
    private readonly IUserPreferencesStore _preferences;
    private readonly PendingReminderDispatcher _pendingReminders;
    private readonly RecentProblemStore _recentProblems;
    private readonly ChipUsageStore _chipUsage;
    private readonly LanguageContentReloader _languageContentReloader;
    private readonly Func<INavigationService> _navigationServiceFactory;
    private readonly PsychologyApp.Presentation.Features.ManageProfile.AppLockCoordinator _appLock;
    private readonly IPhoneCall _phoneCall;
    private readonly (ShellContent Content, string Icon)[] _bottomTabs;
    private readonly bool[] _tabsMaterialized;
    private bool _lazyTabsReady;
    private bool _isPreparingDataErase;
    private int? _tabAfterJournalSave;

    public AppShell(
        IPageFactory pageFactory,
        IShellStartupCoordinator startupCoordinator,
        Func<IPracticeReminderCoordinator> practiceReminderCoordinator,
        Func<IQuoteReminderCoordinator> quoteReminderCoordinator,
        Func<IMoodReminderCoordinator> moodReminderCoordinator,
        Func<IChatReminderCoordinator> chatReminderCoordinator,
        ILogger<AppShell> logger,
        IUserPreferencesStore preferences,
        LanguageContentReloader languageContentReloader,
        Func<INavigationService> navigationServiceFactory,
        PsychologyApp.Presentation.Features.ManageProfile.AppLockCoordinator appLock,
        IPhoneCall phoneCall,
        RecentProblemStore recentProblems,
        ChipUsageStore chipUsage)
    {
        long constructorStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        PerfTrace.Event("AppShell constructor entered");
        _navigationServiceFactory = navigationServiceFactory;
        _appLock = appLock;
        _phoneCall = phoneCall;
        _recentProblems = recentProblems;
        _chipUsage = chipUsage;
        _preferences = preferences;
        _pendingReminders = new PendingReminderDispatcher(preferences, navigationServiceFactory);
        _languageContentReloader = languageContentReloader;
        _pageFactory = pageFactory;
        _startupCoordinator = startupCoordinator;
        _practiceReminderCoordinator = practiceReminderCoordinator;
        _quoteReminderCoordinator = quoteReminderCoordinator;
        _moodReminderCoordinator = moodReminderCoordinator;
        _chatReminderCoordinator = chatReminderCoordinator;
        _logger = logger;
        long stepStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        InitializeComponent();
        _bottomTabs =
        [
            (PracticeTab, "Spa"),
            (ChatTab, "Forum"),
            (DetectorTab, "Psychology"),
            (JournalTab, "AutoStories")
        ];
        _tabsMaterialized = new bool[_bottomTabs.Length];
        PerfTrace.Measure("AppShell.InitializeComponent", stepStarted);
        stepStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        ApplyLocalization();
        PerfTrace.Measure("AppShell.ApplyLocalization", stepStarted);
        stepStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        UpdateTabIcons();
        PerfTrace.Measure("AppShell.UpdateTabIcons", stepStarted);
        stepStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        EnsureLazyTabsReady();
        PerfTrace.Measure("AppShell.EnsureLazyTabsReady", stepStarted);
        _preferences.Changed += OnPreferencesChanged;
        if (Microsoft.Maui.Controls.Application.Current is { } app)
        {
            app.RequestedThemeChanged += OnRequestedThemeChanged;
        }
        HandlerChanged += OnShellHandlerChanged;
        PropertyChanged += OnFlyoutPresentationChanged;
        PerfTrace.StartStallWatchdog(Dispatcher);
        Navigating += OnShellNavigating;
        Navigated += OnShellNavigated;
        // While the app lock is due, nothing of the app is drawn: the lock screen is a modal page above this, unaffected.
        _appLock.CoveringChanged += OnAppLockCoveringChanged;
        InitializeAppAsync().FireAndForget();
        PerfTrace.Measure("AppShell constructor", constructorStarted);
    }

    // A named method, so the singleton coordinator's weak event does not have to hold a closure.
    private void OnAppLockCoveringChanged()
    {
        Opacity = _appLock.IsCovering ? 0 : 1;
        if (!_appLock.IsCovering)
        {
            DrainPendingReminders(requireTabRoot: false);
        }
    }

    private void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        PerfTrace.Mark($"Navigating {e.Target?.Location}");
        if (!_isPreparingDataErase && TryResolveTabIndex(e.Target, out int index))
        {
            if (e.CanCancel && e.Source == ShellNavigationSource.ShellItemChanged
                && CurrentPage is JournalPage { ShouldFlushBeforeTabSwitch: true } journal)
            {
                e.Cancel();
                bool saving = _tabAfterJournalSave.HasValue;
                _tabAfterJournalSave = index;
                if (!saving)
                {
                    OpenTabAfterJournalSaveAsync(journal).FireAndForget();
                }

                return;
            }

            EnsureTabMaterialized(index);
        }
    }

    private async Task OpenTabAfterJournalSaveAsync(JournalPage journal)
    {
        int? destination;
        try
        {
            // Return from the cancelling Shell callback before attempting another tab selection.
            await Task.Yield();
            await journal.FlushPendingNoteSaveAsync();
            destination = _tabAfterJournalSave;
        }
        catch (Exception error) when (journal.NoteSaveFailed)
        {
            BestEffort.Report(error);
            // Let the journal show the save error. A subsequent tab tap can leave with the draft still in memory.
            return;
        }
        finally
        {
            _tabAfterJournalSave = null;
        }

        if (destination is int index && CurrentPage == journal && !_isPreparingDataErase && !IsSafetyPageShown)
        {
            ShowTab(GetTabShellContent(index));
        }
    }

    private void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        PerfTrace.Mark($"Navigated {e.Current?.Location}");
        if (_isPreparingDataErase)
        {
            return;
        }

        UpdateTabIcons();
        EnsureCurrentTabMaterialized();
        DrainPendingReminders(requireTabRoot: true);

        if (e.Source != ShellNavigationSource.ShellItemChanged)
        {
            return;
        }

        if (!ReduceMotion.IsEnabled)
        {
            TryPerformTabHaptic();
            TryRefreshTabContentMotion();
        }
    }

    private void TryRefreshTabContentMotion()
    {
        if (GetCurrentTabIndex() is not int index)
        {
            return;
        }

        ContentPage? tabPage = GetTabRootPage(GetTabShellContent(index));
        TabContentMotion.RefreshAsync(tabPage).FireAndForget();
    }

    private static void TryPerformTabHaptic()
    {
        try
        {
            UiHaptics.PerformClick();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Tab haptic skipped ({ex.GetType().Name}).");
        }
    }

    private void OnShellHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler is null)
        {
            return;
        }

        ApplyTabBarChrome();
        ApplyStatusBarChrome(IsDarkRequestedTheme());
        EnsureCurrentTabMaterialized();
    }

    private static ContentPage? GetTabRootPage(ShellContent tab) =>
        tab.Content as ContentPage;

    private void EnsureLazyTabsReady()
    {
        if (_lazyTabsReady)
        {
            return;
        }

        for (int index = 1; index < _tabsMaterialized.Length; index++)
        {
            AssignPlaceholderIfEmpty(index);
        }

        EnsureTabMaterialized(0);
        _lazyTabsReady = true;
    }

    private void AssignPlaceholderIfEmpty(int index)
    {
        if (_tabsMaterialized[index])
        {
            return;
        }

        ShellContent shellContent = GetTabShellContent(index);
        if (shellContent.Content is not null)
        {
            return;
        }

        shellContent.Content = new ContentPage
        {
            BackgroundColor = Colors.Transparent,
            Title = shellContent.Title
        };
    }

    private void EnsureCurrentTabMaterialized()
    {
        if (_isPreparingDataErase)
        {
            return;
        }

        if (GetCurrentTabIndex() is int index)
        {
            EnsureTabMaterialized(index);
        }
    }

    private int? GetCurrentTabIndex()
    {
        ShellContent? activeContent = GetActiveShellContent();
        if (activeContent is null)
        {
            return null;
        }

        int index = GetTabIndex(activeContent);
        return index >= 0 ? index : null;
    }

    private ShellContent? GetActiveShellContent()
    {
        BaseShellItem? current = CurrentItem is TabBar tabBar ? tabBar.CurrentItem : CurrentItem;
        return ShellNavigationResolver.ResolveShellContent(current);
    }

    private static bool TryResolveTabIndex(ShellNavigationState? target, out int index)
    {
        string location = target?.Location.ToString() ?? string.Empty;
        for (int i = 0; i < TabRoutes.Length; i++)
        {
            if (location.Contains(TabRoutes[i], StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    private int GetTabIndex(ShellContent shellContent)
    {
        for (int i = 0; i < _bottomTabs.Length; i++)
        {
            if (ReferenceEquals(_bottomTabs[i].Content, shellContent))
            {
                return i;
            }
        }

        return -1;
    }

    private ShellContent GetTabShellContent(int index) =>
        index >= 0 && index < _bottomTabs.Length ? _bottomTabs[index].Content : PracticeTab;

    /// <summary>Shows a bottom tab: the content is selected in its section and the section in the tab bar.</summary>
    public void ShowTab(ShellContent shellContent)
    {
        EnsureTabMaterialized(GetTabIndex(shellContent));
        if (shellContent.Parent is ShellSection section)
        {
            section.CurrentItem = shellContent;
            if (section.Parent is ShellItem item)
            {
                item.CurrentItem = section;
                CurrentItem = item;
            }
        }
    }

    private void EnsureTabMaterialized(int index)
    {
        if (_isPreparingDataErase || index < 0 || index >= _tabsMaterialized.Length || _tabsMaterialized[index])
        {
            return;
        }

        ShellContent shellContent = GetTabShellContent(index);
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        shellContent.Content = CreateTabPage(index);
        PerfTrace.Measure($"Tab {index} created", started);
        _tabsMaterialized[index] = true;
        UpdateTabPageTitle(shellContent);
    }

    private ContentPage CreateTabPage(int index) => index switch
    {
        0 => _pageFactory.CreateTechniquesPage(),
        1 => _pageFactory.CreateChatListPage(null),
        2 => _pageFactory.CreateTestsListPage(),
        3 => _pageFactory.CreateJournalPage(),
        _ => _pageFactory.CreateTechniquesPage()
    };

    internal void OpenPendingTechniqueIfNeeded() =>
        DispatchPendingRemindersAsync(() => _pendingReminders.OpenPracticeAsync(() => CanOpenPendingReminder)).FireAndForget();

    internal void OpenPendingJournalIfNeeded() =>
        DispatchPendingRemindersAsync(() => _pendingReminders.OpenJournalAsync(() => CanOpenPendingReminder)).FireAndForget();

    internal void OpenPendingContentReminder(ContentReminder reminder) =>
        MainThread.InvokeOnMainThreadAsync(() => _pendingReminders.OpenContentAsync(reminder, () => CanOpenPendingReminder))
            .FireAndForget();

    internal void OnModalPopped(object? sender, ModalPoppedEventArgs args) =>
        DrainPendingReminders(requireTabRoot: false);

    private async Task DispatchPendingRemindersAsync(Func<Task> dispatch)
    {
        await StartupCompleted;
        await MainThread.InvokeOnMainThreadAsync(dispatch);
    }

    private void DrainPendingReminders(bool requireTabRoot)
    {
        if (CanOpenPendingReminder)
        {
            DrainPendingRemindersAfterNavigationAsync(requireTabRoot).FireAndForget();
        }
    }

    private async Task DrainPendingRemindersAfterNavigationAsync(bool requireTabRoot)
    {
        // Shell can raise Navigated synchronously while switching tabs or popping a page.
        await Task.Yield();
        await DispatchPendingRemindersAsync(() => _pendingReminders.DrainAsync(() =>
            CanOpenPendingReminder && (!requireTabRoot ||
                (GetActiveShellContent() is { } tab && GetTabRootPage(tab) is { } root && ReferenceEquals(CurrentPage, root)))));
    }

    internal bool IsPracticeTabActive => ReferenceEquals(GetActiveShellContent(), PracticeTab);

    internal bool CanOpenPendingReminder =>
        StartupCompleted.IsCompletedSuccessfully && !_isPreparingDataErase && !_appLock.IsCovering
        && _preferences.Load().HasCompletedOnboarding && !IsSafetyPageShown
        && ReferenceEquals(Window?.Page, this) && Navigation.ModalStack.Count == 0;

    private readonly TaskCompletionSource _startupCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _initialLockCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done once onboarding, app lock and the safety gate have completed for this launch.</summary>
    internal Task StartupCompleted => _startupCompleted.Task;

    internal Task InitialLockCompleted => _initialLockCompleted.Task;

    /// <summary>The safety gate is on screen: a tap on a reminder or the widget must not move the person away from it.</summary>
    internal static bool IsSafetyPageShown =>
        Current?.CurrentPage is Pages.ClinicalCare.CrisisHub.CrisisHubPage or Pages.ClinicalCare.RiskCheck.RiskCheckPage;

    public async Task PrepareForEraseAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            _isPreparingDataErase = true;
            IsEnabled = false;
            FlyoutIsPresented = false;

            if (CurrentPage?.Navigation is INavigation navigation && navigation.NavigationStack.Count > 1)
            {
                await navigation.PopToRootAsync(false);
            }

            for (int index = 0; index < _tabsMaterialized.Length; index++)
            {
                ShellContent tab = GetTabShellContent(index);
                if (tab.Content is Page tabRoot
                    && tabRoot.Navigation is INavigation tabNavigation
                    && tabNavigation.NavigationStack.Count > 1)
                {
                    await tabNavigation.PopToRootAsync(false);
                }

                tab.Content = new ContentPage
                {
                    BackgroundColor = Colors.Transparent,
                    Title = tab.Title
                };
                _tabsMaterialized[index] = false;
            }

            await Task.WhenAll(_recentProblems.PrepareForEraseAsync(), _chipUsage.PrepareForEraseAsync());
        });
        await _languageContentReloader.PrepareForEraseAsync();
    }

    public async Task CompleteEraseAsync(bool databaseReady)
    {
        if (!databaseReady)
        {
            Window? window;
            while ((window = Window) is null)
            {
                await Task.Delay(50);
            }

            await _startupCoordinator.InitializeAsync(() => WaitForStartupRetryAsync(window, AppStrings.DataBackupTitle));
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            try
            {
                _recentProblems.CompleteErase();
                _chipUsage.CompleteErase();
                _languageContentReloader.CompleteErase();
                _preferences.ApplyAll();
            }
            finally
            {
                _isPreparingDataErase = false;
                IsEnabled = true;
                ShowTab(PracticeTab);
                UpdateTabIcons();
            }
        });

        await ShowOnboardingIfNeededAsync();
        await CompleteClinicalStartupAsync();
        SyncRemindersFireAndForget();
        DrainPendingReminders(requireTabRoot: false);
    }

    private async Task InitializeAppAsync()
    {
        try
        {
            if (_preferences.Load().HasCompletedOnboarding)
            {
                // Cover returning users' content synchronously while the database is still opening.
                Task unlock = GuardInitialLockAsync();
                await Task.WhenAll(_startupCoordinator.InitializeAsync(), unlock);
            }
            else
            {
                await _startupCoordinator.InitializeAsync();
                await ShowOnboardingIfNeededAsync();
                await GuardInitialLockAsync();
            }

            await CompleteClinicalStartupAsync();
            SyncRemindersFireAndForget();
            _startupCompleted.TrySetResult();
            DrainPendingReminders(requireTabRoot: false);
            _startupCoordinator.StartOptionalWarmup();
        }
        catch (Exception ex)
        {
            _logger.LogError("Shell startup completed with errors ({ExceptionType}).", ex.GetType().Name);
            _startupCompleted.TrySetException(ex);
        }
        finally
        {
            _initialLockCompleted.TrySetResult();
        }
    }

    private async Task GuardInitialLockAsync()
    {
        await _appLock.GuardAsync();
        // A failed database startup may be waiting for a Retry tap when a returning user backgrounds the app.
        _initialLockCompleted.TrySetResult();
    }

    internal void SyncRemindersFireAndForget()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.WhenAll(
                    _practiceReminderCoordinator().SyncAsync(),
                    _quoteReminderCoordinator().SyncAsync(),
                    _moodReminderCoordinator().SyncAsync(),
                    _chatReminderCoordinator().SyncAsync()).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reminder sync failed during startup.");
            }
        });
    }

    private async Task ShowOnboardingIfNeededAsync()
    {
        Page? currentPage = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page;
        if (currentPage?.Navigation is not INavigation navigation)
        {
            return;
        }

        await _startupCoordinator.ShowOnboardingIfNeededAsync(navigation, techniqueId =>
        {
            if (techniqueId is TechniqueId id)
            {
                _preferences.SetPendingTechnique(id);
            }

            return Task.CompletedTask;
        });
    }

    private async Task CompleteClinicalStartupAsync()
    {
        if (!_preferences.Load().HasCompletedOnboarding)
        {
            return;
        }

        Window? window;
        while ((window = Window) is null)
        {
            await Task.Delay(50);
        }

        bool recovering = false;
        await NavigationRetry.CompleteWithRecoveryAsync(() => _startupCoordinator.ShowClinicalGateIfNeededAsync(Navigation), async ex =>
        {
            _logger.LogError("Clinical startup could not present help ({ExceptionType}).", ex.GetType().Name);
            recovering = true;
            IsEnabled = false;
            await WaitForStartupRetryAsync(window, AppStrings.CrisisHubTitle);
        });
        if (recovering)
        {
            IsEnabled = true;
        }
    }

    private async Task WaitForStartupRetryAsync(Window window, string title)
    {
        TaskCompletionSource retryRequested = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Button retry = new() { Text = AppStrings.Repeat, Command = new Command(() => retryRequested.TrySetResult()) };
        Button emergency = new()
        {
            Text = AppStrings.AppLockEmergencyCall,
            Command = new AsyncCommand(() => _phoneCall.TryDialAsync(CrisisLines.For(DeviceCountry.Code).Emergency))
        };
        Label heading = new() { Text = title, FontAttributes = FontAttributes.Bold, FontSize = 20 };
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level1);
        ContentPage recovery = new()
        {
            Title = title,
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(24, 40), Spacing = 16,
                    Children = { heading, new Label { Text = AppStrings.LoadFailed }, emergency, retry }
                }
            }
        };
        window.Page = recovery;
        await retryRequested.Task;
        window.Page = this;
    }
}
