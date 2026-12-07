using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Application.Practice;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.ViewModels;
using System.Collections.ObjectModel;
using System.Windows.Input;

using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession.SubViewModels.PaperList;

public partial class PaperListViewModel : BaseViewModel, ITechniqueSessionScreen
{
    private readonly bool _clearTextAfterAdd;
    private readonly TechniqueId _techniqueId;
    private readonly IUserProgressService _userProgressService;
    private readonly ListTechniqueSessionHelper _sessionHelper;
    private readonly PaperListDraftCoordinator _draftCoordinator;
    private readonly DateTime _sessionStartedAt = DateTime.UtcNow;
    private Task _draftLoadTask = Task.CompletedTask;

    public ObservableCollection<Paper> PapersObservableCollection { get; private set; } = [];
    public Command AddCommand { get; private set; } = default!;
    public Command<Paper> DeleteCommand { get; private set; } = default!;
    public ICommand BackCommand { get; private set; } = default!;
    public ICommand CompleteCommand { get; private set; } = default!;

    private readonly IUiHaptics _haptics;

    public PaperListViewModel(
        INavigationService navigationService,
        TechniqueId techniqueId,
        bool clearTextAfterAdd,
        IUserProgressService userProgressService,
        ListTechniqueSessionHelper sessionHelper,
        PaperListDraftCoordinator draftCoordinator,
        ITechniqueCatalogService techniqueCatalogService,
        IUiHaptics haptics)
    {
        _haptics = haptics;
        TechniqueCatalogService = techniqueCatalogService;
        _techniqueId = techniqueId;
        _clearTextAfterAdd = clearTextAfterAdd;
        _userProgressService = userProgressService;
        _sessionHelper = sessionHelper;
        _draftCoordinator = draftCoordinator;
        _draftCoordinator.Attach(_techniqueId.ToString(), _userProgressService);
        BindNavigation(navigationService);
        AddCommand = new Command(ToAdd);
        DeleteCommand = new Command<Paper>(DeleteItem);
        BackCommand = new AsyncCommand(GoBackAsync);
        CompleteCommand = new AsyncCommand(CompleteSessionAsync);
        Finish = CompleteCommand;
        _draftLoadTask = LoadDraftAsync();
        _draftLoadTask.FireAndForget();
    }

    internal Task WaitForDraftLoadAsync() => _draftLoadTask;
}
