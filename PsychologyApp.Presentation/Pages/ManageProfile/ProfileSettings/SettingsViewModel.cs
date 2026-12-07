using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Features.ManageProfile;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Notifications;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Preferences;
using PsychologyApp.Presentation.Shared.ViewModels;
using System.Windows.Input;

namespace PsychologyApp.Presentation.Pages.ManageProfile.ProfileSettings;

public partial class SettingsViewModel : BaseViewModel
{
    private static readonly TimeSpan AutoSaveDebounceDelay = TimeSpan.FromMilliseconds(700);
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IUserPreferencesStore _userPreferencesStore;
    private readonly SettingsPreferencesPresenter _presenter;
    private readonly ILanguageContentReloader _languageContentReloader;
    private readonly IPracticeReminderCoordinator _practiceReminderCoordinator;
    private readonly IQuoteReminderCoordinator _quoteReminderCoordinator;
    private readonly IMoodReminderCoordinator _moodReminderCoordinator;
    private readonly IChatReminderCoordinator _chatReminderCoordinator;
    private readonly IAppBrowser _browser;
    private readonly bool _areRemindersSupported;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private CancellationTokenSource? _autoSaveDebounceCts;
    private UserPreferencesState _savedState;
    private UserPreferencesState _practiceReminderState;
    private UserPreferencesState _quoteReminderState;
    private UserPreferencesState _moodReminderState;
    private UserPreferencesState _chatReminderState;

    public bool AreRemindersSupported => _areRemindersSupported;


    public SettingsViewModel(
        INavigationService navigationService,
        IUserPreferencesStore userPreferencesStore,
        SettingsPreferencesPresenter presenter,
        ILanguageContentReloader languageContentReloader,
        IPracticeReminderCoordinator practiceReminderCoordinator,
        IQuoteReminderCoordinator quoteReminderCoordinator,
        IMoodReminderCoordinator moodReminderCoordinator,
        IChatReminderCoordinator chatReminderCoordinator,
        IPracticeReminderScheduler practiceReminderScheduler,
        IDialogService dialogService,
        IAppBrowser browser)
    {
        BindPreferences(userPreferencesStore);
        _navigationService = navigationService;
        _dialogService = dialogService;
        _userPreferencesStore = userPreferencesStore;
        _presenter = presenter;
        _languageContentReloader = languageContentReloader;
        _practiceReminderCoordinator = practiceReminderCoordinator;
        _quoteReminderCoordinator = quoteReminderCoordinator;
        _moodReminderCoordinator = moodReminderCoordinator;
        _chatReminderCoordinator = chatReminderCoordinator;
        _browser = browser;
        _areRemindersSupported = practiceReminderScheduler.IsSupported;
        ModuleName = AppStrings.ShellTabPractice;
        PageName = AppStrings.SettingsTitle;

        BindNavigation(navigationService);
        _savedState = _userPreferencesStore.Load();
        _adsDisabled = _savedState.AdsDisabled;
        _practiceReminderState = _quoteReminderState = _moodReminderState = _chatReminderState = _savedState;
        LoadFromPreferences();
        RefreshPickerDisplays();
        NotifyLocalizedLabelsChanged();

        Finish = new AsyncCommand(SaveAndGoBackAsync);
        ReplayOnboardingCommand = new AsyncCommand(ReplayOnboardingAsync);
        ApplyAdCodeCommand = new AsyncCommand(ApplyAdCodeAsync);
        OpenAdsPrivacyPolicyCommand = new AsyncCommand(OpenAdsPrivacyPolicyAsync);
    }

    public ICommand ReplayOnboardingCommand { get; }
    public ICommand ApplyAdCodeCommand { get; }
    public ICommand OpenAdsPrivacyPolicyCommand { get; }
}
