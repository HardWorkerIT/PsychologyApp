using System.ComponentModel;
using PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueSession;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Widgets.TechniqueBodies;

public partial class EntryFormBody : ContentView
{
    private const double SlideDistance = 36;

    private TechniqueSessionViewModel? _observedViewModel;
    private int _shownStep;

    public EntryFormBody()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Takes "Back / Next" off the card so the page can pin them to the bottom of the screen, under the thumb.
    /// The controls keep their bindings; the caller gives them the same binding context.
    /// </summary>
    public View DetachNavigation()
    {
        if (WizardNav.Parent is Layout card)
        {
            card.Children.Remove(WizardNav);
        }

        return WizardNav;
    }

    internal void SetExerciseFocused(bool focused)
    {
        FormHeading.IsVisible = !focused;
        FormProgress.IsVisible = !focused;
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        ObserveViewModel(Handler is null ? null : BindingContext as TechniqueSessionViewModel);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        ObserveViewModel(Handler is null ? null : BindingContext as TechniqueSessionViewModel);
    }

    private void ObserveViewModel(TechniqueSessionViewModel? viewModel)
    {
        if (ReferenceEquals(_observedViewModel, viewModel))
        {
            return;
        }

        if (_observedViewModel is not null)
        {
            _observedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _observedViewModel = viewModel;
        if (viewModel is not null)
        {
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _shownStep = viewModel.CurrentStepIndex;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not TechniqueSessionViewModel viewModel)
        {
            return;
        }

        if (e.PropertyName == nameof(TechniqueSessionViewModel.CurrentStepIndex))
        {
            int direction = Math.Sign(viewModel.CurrentStepIndex - _shownStep);
            _shownStep = viewModel.CurrentStepIndex;
            SlideInAsync(direction).FireAndForget();
        }
    }

    /// <summary>The next question comes in from the right, the previous one from the left, like turning a page.</summary>
    private async Task SlideInAsync(int direction)
    {
        if (direction == 0 || !UiAnimations.ShouldAnimate(FieldHost))
        {
            await UiAnimations.SafeRevealLiteAsync(FieldHost, allowHidden: true);
            return;
        }

        FieldHost.CancelAnimations();
        FieldHost.TranslationX = direction * SlideDistance;
        FieldHost.Opacity = 0;
        await Task.WhenAll(
            FieldHost.TranslateToAsync(0, 0, UiAnimations.MediumDuration, Easing.CubicOut),
            FieldHost.FadeToAsync(1, UiAnimations.MediumDuration, Easing.CubicOut));
    }
}
