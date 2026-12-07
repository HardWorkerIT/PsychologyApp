using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Application.Practice;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.ViewModels;
using System.Windows.Input;

using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;

public partial class TechniqueSessionViewModel : BaseViewModel, ITechniqueSessionScreen
{
    private readonly TechniqueId _techniqueId;
    private readonly IUserProgressService _userProgressService;
    private readonly ListTechniqueSessionHelper _sessionHelper;
    private readonly EntryDraftCoordinator _entryDraftCoordinator;
    private readonly DateTime _sessionStartedAt = DateTime.UtcNow;

    public ICommand BackCommand { get; }
    public ICommand CompleteCommand { get; }

    private readonly IUiHaptics _haptics;

    public TechniqueSessionViewModel(
        TechniqueId techniqueId,
        INavigationService navigationService,
        IUserProgressService userProgressService,
        ListTechniqueSessionHelper sessionHelper,
        EntryDraftCoordinator entryDraftCoordinator,
        ITechniqueCatalogService techniqueCatalogService,
        IUiHaptics haptics,
        ISupportPhraseSuggester? supportPhraseSuggester = null,
        RecentProblemStore? recentProblems = null,
        PsychologyApp.Presentation.Shared.Services.Preferences.ChipUsageStore? chipUsage = null)
    {
        _haptics = haptics;
        _chipUsage = chipUsage;
        TechniqueCatalogService = techniqueCatalogService;
        _techniqueId = techniqueId;
        _userProgressService = userProgressService;
        _sessionHelper = sessionHelper;
        _entryDraftCoordinator = entryDraftCoordinator;
        _phraseSuggester = supportPhraseSuggester;
        _recentProblems = recentProblems;
        _entryDraftCoordinator.Attach(_techniqueId, Entries, _userProgressService);

        BindNavigation(navigationService);

        BackCommand = new AsyncCommand(SaveDraftAndGoBackAsync);
        CompleteCommand = new AsyncCommand(CompleteSessionAsync);
        Finish = CompleteCommand;
        InitializeWizardCommands();
    }
}
