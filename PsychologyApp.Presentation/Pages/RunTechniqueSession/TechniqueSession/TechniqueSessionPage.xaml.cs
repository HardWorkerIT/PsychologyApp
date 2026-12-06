using System.ComponentModel;
using PsychologyApp.Application.Abstractions.Analytics;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Features.RunTechniqueSession.Index;
using PsychologyApp.Presentation.Features.RunTechniqueSession.DependencyInjection;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.BreathingImmersive;
using PsychologyApp.Presentation.Widgets.BalloonPop;
using PsychologyApp.Presentation.Widgets.BreathingPacer;
using PsychologyApp.Presentation.Widgets.BusyMind;
using PsychologyApp.Presentation.Widgets.MuscleRelax;
using PsychologyApp.Presentation.Widgets.TechniqueBodies;
using PsychologyApp.Presentation.Widgets.PracticeStages;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;
using PsychologyApp.Presentation.Shared.ViewModels;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;

public partial class TechniqueSessionPage : ContentPage
{
    internal IPageAnalyticsService AnalyticsService { get; }

    private readonly ITechniqueViewModelFactory _techniqueViewModelFactory;
    private readonly TechniqueCatalogGateway _techniqueCatalog;
    private readonly TechniqueId _techniqueId;
    private readonly INavigation _hostNavigation;
    private bool _initialized;
    private bool _initializing;
    private bool _bodyLoaded;
    private CancellationTokenSource? _zoomLifetime;
    private TechniqueSessionViewModel? _stepVisibilityViewModel;
    private PropertyChangedEventHandler? _stepVisibilityHandler;
    private Action? _applyStepVisibility;
    private bool _stepVisibilitySubscribed;
    private bool _pageIsVisible;
    private readonly KeyboardResize _keyboard = new();

    public TechniqueSessionPage(
        ITechniqueViewModelFactory techniqueViewModelFactory,
        IPageAnalyticsService pageAnalyticsService,
        TechniqueCatalogGateway techniqueCatalog,
        TechniqueId techniqueId,
        INavigation hostNavigation)
    {
        AnalyticsService = pageAnalyticsService;
        _techniqueViewModelFactory = techniqueViewModelFactory;
        _techniqueCatalog = techniqueCatalog;
        _techniqueId = techniqueId;
        _hostNavigation = hostNavigation;
        InitializeComponent();
        InitializationNavigation.BackCommand = new AsyncCommand(LeaveFailedSessionAsync);
        InitializationRetry.RetryCommand = new AsyncCommand(InitializeSessionAsync);

        // Hidden until the zoom from the tapped card is ready, so the full screen does not flash first.
        _zoomPending = !ReduceMotion.IsEnabled && TapOrigin.HasRecentTap;
        if (_zoomPending)
        {
            ZoomHost.Opacity = 0;
        }
    }

    private bool _zoomPending;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _pageIsVisible = true;
        AttachStepVisibilityHandler();
        _keyboard.Enable();
        if (_zoomPending)
        {
            CancellationTokenSource zoomLifetime = new();
            _zoomLifetime = zoomLifetime;
            PlayZoomAsync(zoomLifetime).FireAndForget();
        }

        InitializeSessionAsync().FireAndForget();
    }

    /// <summary>The screen grows out of the card that was tapped to open it, instead of just appearing.</summary>
    private async Task PlayZoomAsync(CancellationTokenSource lifetime)
    {
        if (!_zoomPending)
        {
            if (ReferenceEquals(_zoomLifetime, lifetime))
            {
                _zoomLifetime = null;
            }

            lifetime.Dispose();
            return;
        }

        _zoomPending = false;
        CancellationToken cancellationToken = lifetime.Token;
        try
        {
            for (int attempt = 0; attempt < 30 && Width <= 0; attempt++)
            {
                await Task.Delay(16, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (TapOrigin.TakeStartFor(Width, Height) is not { } start)
            {
                ZoomHost.Scale = 1;
                ZoomHost.TranslationX = 0;
                ZoomHost.TranslationY = 0;
                ZoomHost.Opacity = 1;
                return;
            }

            ZoomHost.AnchorX = 0.5;
            ZoomHost.AnchorY = 0.5;
            ZoomHost.Scale = start.Scale;
            ZoomHost.TranslationX = start.TranslationX;
            ZoomHost.TranslationY = start.TranslationY;
            ZoomHost.Opacity = 1;
            await Task.WhenAll(
                ZoomHost.ScaleToAsync(1, UiAnimations.MediumDuration + 60, Easing.CubicOut),
                ZoomHost.TranslateToAsync(0, 0, UiAnimations.MediumDuration + 60, Easing.CubicOut))
                .WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(_zoomLifetime, lifetime))
            {
                _zoomLifetime = null;
            }

            lifetime.Dispose();
        }
    }

    private async Task InitializeSessionAsync()
    {
        if (_initialized || _initializing)
        {
            return;
        }

        _initializing = true;
        try
        {
            BaseViewModel viewModel = await _techniqueViewModelFactory.CreateAsync(_techniqueId, new NavigationContext(_hostNavigation, this));
            BindingContext = viewModel;
            await EnsureBodyLoadedAsync();
            _initialized = true;
            InitializationError.IsVisible = false;
            SessionShell.IsVisible = true;
        }
        catch (Exception ex)
        {
            BestEffort.Report(ex);
            if (_pageIsVisible)
            {
                InitializationNavigation.TitleText = AppStrings.TechniqueTitle;
                InitializationNavigation.BackText = AppStrings.Back;
                InitializationRetry.FailedText = AppStrings.LoadFailed;
                InitializationRetry.RetryText = AppStrings.RetryQuestion;
                SessionShell.IsVisible = false;
                InitializationError.IsVisible = true;
            }
        }
        finally
        {
            _initializing = false;
        }
    }

    private Task LeaveFailedSessionAsync() => NavigationCoordinator.RunAsync(async () =>
    {
        INavigation navigation = Navigation;
        if (ReferenceEquals(navigation.NavigationStack.LastOrDefault(), this))
        {
            await navigation.PopAsync();
        }
    });

    private async Task EnsureBodyLoadedAsync()
    {
        if (_bodyLoaded || SessionShell.BodyContent is not null)
        {
            return;
        }

        TechniqueDefinition definition = await _techniqueCatalog.GetAsync(_techniqueId);
        View body = TechniqueBodyFactory.Create(definition.UiKind);
        body.BindingContext = BindingContext;

        SessionShell.HeroIcon = definition.ListIcon;
        SessionShell.HeroFlavor = TechniqueFlavors.For(_techniqueId).ToString();
        SessionShell.HeroMeta = AppStrings.TechniqueMetaLine(AppStrings.TechniqueDuration(definition.ListDurationMinutes), definition.Theme);
        SessionShell.HeroSubtitle = definition.ListSubtitle;

        // Breathing gets a circle to breathe with above the usual notes form.
        VerticalStackLayout content = new() { Spacing = 8 };
        View? exercise = _techniqueId switch
        {
            TechniqueId.Breathing => new BreathingPacerView
            {
                Pattern = BreathingPattern.Calm,
                FullscreenCommand = new Command(OpenImmersiveBreathing)
            },
            TechniqueId.Balloons => new BalloonPopView(),
            TechniqueId.CyclicSigh => new BreathingPacerView { Pattern = BreathingPattern.CyclicSigh },
            TechniqueId.MuscleRelax => new MuscleRelaxView(),
            TechniqueId.BusyMind => new BusyMindView(),
            _ => null
        };
        if (exercise is not null)
        {
            content.Children.Add(exercise);
            if (_techniqueId == TechniqueId.Breathing && exercise is BreathingPacerView pacer)
            {
                pacer.UseSessionLayout(
                    $"{AppStrings.PracticeFilterBody.ToUpperInvariant()} · {AppStrings.TechniqueDuration(definition.ListDurationMinutes)}",
                    AppStrings.BreathSessionInstruction);
            }
        }

        content.Children.Add(body);

        // Practices done in the imagination get a stage where the written problem becomes something to shrink, dissolve or let go.
        if (PracticeStageFactory.Create(_techniqueId) is { } stage)
        {
            stage.BindingContext = BindingContext;
            content.Children.Add(stage);
        }

        // Steps walked one by one, or acted out on a stage, need no long list above them: it folds to one line.
        SessionShell.AlgorithmFolded = (definition.Entries?.Count ?? 0) > 1 || content.Children.Count > 1;
        if (body is EntryFormBody form)
        {
            SessionShell.FooterContent = form.DetachNavigation();
            if ((definition.Entries?.Count ?? 0) > 1)
            {
                SessionShell.PrioritizeStep();
            }
        }

        SessionShell.BodyContent = content;
        if (body is EntryFormBody || exercise is not null)
        {
            TrackActiveStep(exercise, body as EntryFormBody);
        }
        _bodyLoaded = true;
    }

    /// <summary>
    /// The exercise belongs to the step of the practice itself, between the ratings: shown over "tension before" it came first on the
    /// screen, and people started breathing before rating how they felt, which left nothing to compare the "after" with.
    /// </summary>
    private void TrackActiveStep(View? exercise, EntryFormBody? form)
    {
        if (BindingContext is not TechniqueSessionViewModel session)
        {
            return;
        }

        // The steps may arrive after the body is built (a saved draft is read first), so this follows them rather than looking once.
        void Apply()
        {
            if (exercise is not null)
            {
                exercise.IsVisible = !session.IsWizardMode
                    || session.CurrentEntry?.Kind is not (EntryFieldKind.Rating0To10 or EntryFieldKind.RatingNeg10To10);
            }
            if (_techniqueId == TechniqueId.Breathing && exercise is BreathingPacerView pacer)
            {
                SessionShell.SetExerciseFocused(exercise.IsVisible);
                SessionShell.SetExerciseActionsInline(exercise.IsVisible && form is not null);
                if (form is not null)
                {
                    form.SetExerciseFocused(exercise.IsVisible);
                    form.IsVisible = !exercise.IsVisible;
                }
                pacer.SetSessionProgress(session.StepProgressText, session.StepProgress);
            }
        }
        DetachStepVisibilityHandler();
        _stepVisibilityViewModel = session;
        _applyStepVisibility = Apply;
        _stepVisibilityHandler = (_, e) =>
        {
            if (e.PropertyName is nameof(TechniqueSessionViewModel.CurrentStepIndex) or nameof(TechniqueSessionViewModel.CurrentEntry)
                or nameof(TechniqueSessionViewModel.IsWizardMode))
            {
                bool moved = e.PropertyName == nameof(TechniqueSessionViewModel.CurrentStepIndex);
                if (moved)
                {
                    DismissKeyboard();
                }
                Apply();
                if (moved)
                {
                    SessionShell.ScrollToStepAsync().FireAndForget();
                }
            }
        };
        AttachStepVisibilityHandler();
    }

    private void AttachStepVisibilityHandler()
    {
        if (_pageIsVisible && !_stepVisibilitySubscribed && _stepVisibilityViewModel is not null && _stepVisibilityHandler is not null)
        {
            _stepVisibilityViewModel.PropertyChanged += _stepVisibilityHandler;
            _stepVisibilitySubscribed = true;
        }

        _applyStepVisibility?.Invoke();
    }

    private void DetachStepVisibilityHandler()
    {
        if (_stepVisibilitySubscribed && _stepVisibilityViewModel is not null && _stepVisibilityHandler is not null)
        {
            _stepVisibilityViewModel.PropertyChanged -= _stepVisibilityHandler;
            _stepVisibilitySubscribed = false;
        }
    }

    // Through the coordinator, so a quick second tap does not stack a second full-screen pacer over the first.
    private void OpenImmersiveBreathing() =>
        SafeAsync.Run(() => NavigationCoordinator.RunPushAsync(() => Navigation.PushModalAsync(new BreathingImmersivePage(BreathingPattern.Calm))));

    protected override void OnDisappearing()
    {
        _pageIsVisible = false;
        DismissKeyboard();
        DetachStepVisibilityHandler();
        base.OnDisappearing();
        CancellationTokenSource? zoomLifetime = _zoomLifetime;
        _zoomLifetime = null;
        zoomLifetime?.Cancel();
        ZoomHost.CancelAnimations();
        ZoomHost.Scale = 1;
        ZoomHost.TranslationX = 0;
        ZoomHost.TranslationY = 0;
        ZoomHost.Opacity = 1;
        _keyboard.Restore();
        if (BindingContext is TechniqueSessionViewModel sessionViewModel)
        {
            sessionViewModel.SaveEntryDraftIfNeeded();
        }
    }

    private void DismissKeyboard()
    {
        if (VisualTreeSearch.FindFirst<InputView>(this, field => field.IsFocused) is { } input)
        {
            input.HideSoftInputAsync(CancellationToken.None).FireAndForget();
            input.Unfocus();
        }
    }
}
