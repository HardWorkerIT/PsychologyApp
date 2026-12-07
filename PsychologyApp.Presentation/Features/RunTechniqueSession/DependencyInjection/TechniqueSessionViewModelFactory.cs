using PsychologyApp.Presentation.App.Providers;
using PsychologyApp.Application.Practice;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession.SubViewModels.Polarity;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession.SubViewModels.PaperList;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueCreated;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PsychologyApp.Application.Configuration;
using PsychologyApp.Application.Technique;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Toasts;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueDesigner;
using PsychologyApp.Presentation.Shared.ViewModels;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession.DependencyInjection;

public interface ICreatedViewModelFactory
{
    CreatedViewModel Create(ContentPage page, long techniqueId);
}

public sealed class CreatedViewModelFactory(
    ITechniqueService techniqueService,
    IDialogService dialogService,
    ITechniqueMessenger techniqueMessenger,
    ILogger<CreatedViewModel> logger,
    IOptions<AppSettings> settings,
    IUserProgressService userProgressService,
    CustomTechniqueSessionOperations sessionOperations,
    TechniqueSessionCompletionService sessionCompletionService,
    Func<NavigationContext, INavigationService> navigationServiceFactory) : ViewModelFactoryBase, ICreatedViewModelFactory
{
    public CreatedViewModel Create(ContentPage page, long techniqueId) =>
        new(
            techniqueId,
            dialogService,
            techniqueService,
            techniqueMessenger,
            logger,
            settings,
            ResolveNavigation(navigationServiceFactory, page),
            userProgressService,
            sessionOperations,
            sessionCompletionService);
}

public interface IDesignerViewModelFactory
{
    DesignerViewModel Create(ContentPage page, long techniqueId);
}

public sealed class DesignerViewModelFactory(
    ITechniqueService techniqueService,
    ITechniqueMessenger techniqueMessenger,
    DesignerTechniqueOperations techniqueOperations,
    IToastService toastService,
    ILogger<DesignerViewModel> logger,
    IOptions<AppSettings> settings,
    PsychologyApp.Presentation.Shared.Services.Dialogs.IDialogService dialogService,
    Func<NavigationContext, INavigationService> navigationServiceFactory) : ViewModelFactoryBase, IDesignerViewModelFactory
{
    public DesignerViewModel Create(ContentPage page, long techniqueId) =>
        new(
            techniqueId,
            techniqueService,
            techniqueMessenger,
            techniqueOperations,
            toastService,
            logger,
            settings,
            ResolveNavigation(navigationServiceFactory, page),
            dialogService);
}

public interface ITechniqueViewModelFactory
{
    BaseViewModel Create(TechniqueId techniqueId, NavigationContext context);

    Task<BaseViewModel> CreateAsync(TechniqueId techniqueId, NavigationContext context);
}

public sealed class TechniqueViewModelFactory(
    Func<NavigationContext, INavigationService> navigationServiceFactory,
    ITechniqueCatalogService techniqueCatalogService,
    IUserProgressService userProgressService,
    TechniqueSessionCompletionService sessionCompletionService,
    Func<EntryDraftCoordinator> entryDraftCoordinatorFactory,
    Func<PaperListDraftCoordinator> paperListDraftCoordinatorFactory,
    Func<PolarityListDraftCoordinator> polarityListDraftCoordinatorFactory,
    ISupportPhraseSuggester supportPhraseSuggester,
    IUiHaptics haptics,
    RecentProblemStore recentProblems,
    PsychologyApp.Presentation.Shared.Services.Preferences.ChipUsageStore chipUsage) : ViewModelFactoryBase, ITechniqueViewModelFactory
{
    public BaseViewModel Create(TechniqueId techniqueId, NavigationContext context) =>
        CreateViewModel(techniqueId, context);

    public async Task<BaseViewModel> CreateAsync(TechniqueId techniqueId, NavigationContext context)
    {
        BaseViewModel viewModel = CreateViewModel(techniqueId, context);
        await viewModel.InitializeTechniqueAsync(techniqueId);
        switch (viewModel)
        {
            case TechniqueSessionViewModel techniqueSession:
                await techniqueSession.WaitForDraftLoadAsync();
                break;
            case PaperListViewModel paperList:
                await paperList.WaitForDraftLoadAsync();
                break;
            case PolarityViewModel polarity:
                await polarity.WaitForDraftLoadAsync();
                break;
        }

        return viewModel;
    }

    private BaseViewModel CreateViewModel(TechniqueId techniqueId, NavigationContext context)
    {
        INavigationService navigationService = navigationServiceFactory(context);
        ListTechniqueSessionHelper sessionHelper = new(
            sessionCompletionService,
            userProgressService,
            navigationService);

        return techniqueId switch
        {
            TechniqueId.Paper => new PaperListViewModel(navigationService, TechniqueId.Paper, clearTextAfterAdd: true, userProgressService, sessionHelper, paperListDraftCoordinatorFactory(), techniqueCatalogService, haptics),
            TechniqueId.Polarity => new PolarityViewModel(navigationService, userProgressService, sessionHelper, polarityListDraftCoordinatorFactory(), techniqueCatalogService, haptics),
            TechniqueId.Copied => new PaperListViewModel(navigationService, TechniqueId.Copied, clearTextAfterAdd: false, userProgressService, sessionHelper, paperListDraftCoordinatorFactory(), techniqueCatalogService, haptics),
            _ => new TechniqueSessionViewModel(techniqueId, navigationService, userProgressService, sessionHelper, entryDraftCoordinatorFactory(), techniqueCatalogService, haptics, supportPhraseSuggester, recentProblems, chipUsage)
        };
    }
}
