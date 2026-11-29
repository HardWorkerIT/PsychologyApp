using System.Collections;
using System.Windows.Input;
using CommunityToolkit.Maui.Extensions;
using PsychologyApp.Presentation.Shared.UI.Overlays;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Widgets.TechniqueSessionShell;

public partial class TechniquePageShell : ContentView
{
    public static readonly BindableProperty TitleTextProperty =
        BindableProperty.Create(nameof(TitleText), typeof(string), typeof(TechniquePageShell), string.Empty);

    public static readonly BindableProperty AlgorithmProperty =
        BindableProperty.Create(nameof(Algorithm), typeof(IEnumerable), typeof(TechniquePageShell), propertyChanged: OnAlgorithmChanged);

    private static void OnAlgorithmChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var shell = (TechniquePageShell)bindable;
        if (oldValue is System.Collections.Specialized.INotifyCollectionChanged oldSteps)
        {
            oldSteps.CollectionChanged -= shell.OnAlgorithmItemsChanged;
        }

        if (newValue is System.Collections.Specialized.INotifyCollectionChanged newSteps)
        {
            newSteps.CollectionChanged += shell.OnAlgorithmItemsChanged;
        }

        shell.ApplyFold();
    }

    private void OnAlgorithmItemsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => ApplyFold();

    public static readonly BindableProperty BackCommandProperty =
        BindableProperty.Create(nameof(BackCommand), typeof(ICommand), typeof(TechniquePageShell));

    public static readonly BindableProperty TheoryCommandProperty =
        BindableProperty.Create(nameof(TheoryCommand), typeof(ICommand), typeof(TechniquePageShell));

    public static readonly BindableProperty FinishCommandProperty =
        BindableProperty.Create(nameof(FinishCommand), typeof(ICommand), typeof(TechniquePageShell));

    public static readonly BindableProperty FinishEnabledProperty =
        BindableProperty.Create(nameof(FinishEnabled), typeof(bool), typeof(TechniquePageShell), true, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyActionBar());

    public static readonly BindableProperty HasForwardStepProperty =
        BindableProperty.Create(nameof(HasForwardStep), typeof(bool), typeof(TechniquePageShell), false, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyActionBar());

    public bool HasForwardStep
    {
        get => (bool)GetValue(HasForwardStepProperty);
        set => SetValue(HasForwardStepProperty, value);
    }

    /// <summary>Controls of the body that belong under the thumb (the step-by-step "Back / Next"): shown in the pinned bar above "Finish".</summary>
    public static readonly BindableProperty FooterContentProperty =
        BindableProperty.Create(nameof(FooterContent), typeof(View), typeof(TechniquePageShell), propertyChanged: OnFooterContentChanged);

    public View? FooterContent
    {
        get => (View?)GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    private static void OnFooterContentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var shell = (TechniquePageShell)bindable;
        if (oldValue is View oldFooter)
        {
            oldFooter.PropertyChanged -= shell.OnFooterPropertyChanged;
            shell.FooterHost.Children.Remove(oldFooter);
        }

        if (newValue is View newFooter)
        {
            newFooter.BindingContext = shell.BindingContext;
            newFooter.PropertyChanged += shell.OnFooterPropertyChanged;
            shell.FooterHost.Children.Add(newFooter);
        }

        shell.ApplyActionBar();
    }

    private void OnFooterPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IsVisible))
        {
            ApplyActionBar();
        }
    }

    /// <summary>The bar takes room only while it has something to press.</summary>
    private void ApplyActionBar()
    {
        if (ActionBar is null)
        {
            return;
        }

        bool footer = FooterContent?.IsVisible == true;
        FooterHost.IsVisible = footer;
        FinishButton.IsVisible = FinishEnabled && !HasForwardStep;
        ResumeLaterButton.IsVisible = HasForwardStep;
        ActionBar.IsVisible = footer || FinishEnabled;
    }

    private Page? FindHostPage()
    {
        for (Element? parent = Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is Page page)
            {
                return page;
            }
        }

        return null;
    }

    internal Action? OpenExerciseFullscreen { get; set; }
    private Func<Task>? OpenExerciseNotesAsync { get; set; }

    internal Task ScrollToContentAsync(VisualElement view) =>
        SessionScroll.ScrollToAsync(view, ScrollToPosition.Start, animated: !ReduceMotion.IsEnabled);

    internal Task ScrollToStartAsync() => SessionScroll.ScrollToAsync(0, 0, animated: false);

    internal void SetExerciseFocused(bool focused)
    {
        Hero.IsVisible = HasHero && !focused;
        StepsSummary.IsVisible = !focused && AlgorithmFolded && Algorithm?.Cast<object>().Any() == true;
        if (focused)
        {
            _algorithmOpened = false;
            Steps.IsVisible = false;
        }
        else
        {
            ApplyFold();
        }
    }

    internal void SetExerciseActionsInline(bool inline)
    {
        if (inline && ReferenceEquals(ActionBar.Parent, ShellLayout))
        {
            ShellLayout.Children.Remove(ActionBar);
            SessionContent.Children.Add(ActionBar);
        }
        else if (!inline && ReferenceEquals(ActionBar.Parent, SessionContent))
        {
            SessionContent.Children.Remove(ActionBar);
            ShellLayout.Children.Add(ActionBar);
        }

        ActionBar.Padding = inline ? new Thickness(0, 0, 0, 8) : new Thickness(16, 10, 16, 14);
        ActionBarDivider.IsVisible = !inline;
    }

    private string _exerciseNotesTitle = string.Empty;

    internal void SetExerciseNotes(string title, Func<Task>? openNotesAsync)
    {
        _exerciseNotesTitle = title;
        OpenExerciseNotesAsync = openNotesAsync;
    }

    private bool _optionsOpen;

    private void OnOptionsTapped(object? sender, TappedEventArgs e) => ShowOptionsAsync().FireAndForget();

    private async Task ShowOptionsAsync()
    {
        if (_optionsOpen || FindHostPage() is not { } page)
        {
            return;
        }

        _optionsOpen = true;
        string? selection;
        try
        {
            List<DialogOptionItem> options = [new("theory", TheoryText, IconName: "MenuBook")];
            if (Algorithm?.Cast<object>().Any() == true)
            {
                options.Add(new("instructions", AppStrings.TechniqueInstructions, IconName: "Checklist"));
            }
            if (OpenExerciseFullscreen is not null)
            {
                options.Add(new("fullscreen", AppStrings.BreathFullscreen, IconName: "Fullscreen"));
            }
            if (OpenExerciseNotesAsync is not null && !string.IsNullOrWhiteSpace(_exerciseNotesTitle))
            {
                options.Add(new("notes", _exerciseNotesTitle, IconName: "EditNote"));
            }
            if (FinishEnabled && HasForwardStep)
            {
                options.Add(new("finish", FinishText, IconName: "CheckCircle"));
            }

            var popup = new AppOptionsSheetPopup(TitleText, options, AppStrings.Cancel);
            await page.ShowPopupAsync(popup, AppPopupOptions.OptionsSheet);
            selection = popup.SelectedValue;
        }
        finally
        {
            _optionsOpen = false;
        }

        if (selection == "instructions")
        {
            if (!_algorithmOpened)
            {
                OnStepsSummaryTapped(null, null);
            }

            await SessionScroll.ScrollToAsync(Steps, ScrollToPosition.Start, animated: !ReduceMotion.IsEnabled);
            return;
        }

        if (selection == "notes" && OpenExerciseNotesAsync is { } openNotes)
        {
            await openNotes();
            return;
        }

        if (selection == "fullscreen")
        {
            OpenExerciseFullscreen?.Invoke();
            return;
        }

        ICommand? action = selection switch
        {
            "theory" => TheoryCommand,
            "finish" => FinishCommand,
            _ => null
        };
        if (action?.CanExecute(null) == true)
        {
            action.Execute(null);
        }
    }

    public static readonly BindableProperty BodyContentProperty =
        BindableProperty.Create(
            nameof(BodyContent),
            typeof(View),
            typeof(TechniquePageShell),
            propertyChanged: OnBodyContentChanged);

    public static readonly BindableProperty TheoryTextProperty =
        BindableProperty.Create(nameof(TheoryText), typeof(string), typeof(TechniquePageShell), string.Empty);

    public static readonly BindableProperty AlgorithmTitleTextProperty =
        BindableProperty.Create(nameof(AlgorithmTitleText), typeof(string), typeof(TechniquePageShell), string.Empty);

    public static readonly BindableProperty FinishTextProperty =
        BindableProperty.Create(nameof(FinishText), typeof(string), typeof(TechniquePageShell), string.Empty);

    public string TitleText
    {
        get => (string)GetValue(TitleTextProperty);
        set => SetValue(TitleTextProperty, value);
    }

    public IEnumerable? Algorithm
    {
        get => (IEnumerable?)GetValue(AlgorithmProperty);
        set => SetValue(AlgorithmProperty, value);
    }

    public ICommand? BackCommand
    {
        get => (ICommand?)GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    public ICommand? TheoryCommand
    {
        get => (ICommand?)GetValue(TheoryCommandProperty);
        set => SetValue(TheoryCommandProperty, value);
    }

    public ICommand? FinishCommand
    {
        get => (ICommand?)GetValue(FinishCommandProperty);
        set => SetValue(FinishCommandProperty, value);
    }

    public bool FinishEnabled
    {
        get => (bool)GetValue(FinishEnabledProperty);
        set => SetValue(FinishEnabledProperty, value);
    }

    public View? BodyContent
    {
        get => (View?)GetValue(BodyContentProperty);
        set => SetValue(BodyContentProperty, value);
    }

    public string TheoryText
    {
        get => (string)GetValue(TheoryTextProperty);
        set => SetValue(TheoryTextProperty, value);
    }

    public string AlgorithmTitleText
    {
        get => (string)GetValue(AlgorithmTitleTextProperty);
        set => SetValue(AlgorithmTitleTextProperty, value);
    }

    public string FinishText
    {
        get => (string)GetValue(FinishTextProperty);
        set => SetValue(FinishTextProperty, value);
    }

    public static readonly BindableProperty HeroIconProperty =
        BindableProperty.Create(nameof(HeroIcon), typeof(string), typeof(TechniquePageShell), string.Empty, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyHero());

    public static readonly BindableProperty HeroSubtitleProperty =
        BindableProperty.Create(nameof(HeroSubtitle), typeof(string), typeof(TechniquePageShell), string.Empty, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyHero());

    public static readonly BindableProperty HeroMetaProperty =
        BindableProperty.Create(nameof(HeroMeta), typeof(string), typeof(TechniquePageShell), string.Empty);

    /// <summary>A <c>TechniqueFlavor</c> name: the group colours of the tile.</summary>
    public static readonly BindableProperty HeroFlavorProperty =
        BindableProperty.Create(nameof(HeroFlavor), typeof(string), typeof(TechniquePageShell), string.Empty, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyHero());

    public string HeroIcon
    {
        get => (string)GetValue(HeroIconProperty);
        set => SetValue(HeroIconProperty, value);
    }

    public string HeroSubtitle
    {
        get => (string)GetValue(HeroSubtitleProperty);
        set => SetValue(HeroSubtitleProperty, value);
    }

    public string HeroMeta
    {
        get => (string)GetValue(HeroMetaProperty);
        set => SetValue(HeroMetaProperty, value);
    }

    public string HeroFlavor
    {
        get => (string)GetValue(HeroFlavorProperty);
        set => SetValue(HeroFlavorProperty, value);
    }

    public bool HasHero => !string.IsNullOrWhiteSpace(HeroSubtitle);

    public static readonly BindableProperty AlgorithmFoldedProperty =
        BindableProperty.Create(nameof(AlgorithmFolded), typeof(bool), typeof(TechniquePageShell), false, propertyChanged: (b, _, _) => ((TechniquePageShell)b).ApplyFold());

    /// <summary>
    /// The algorithm shows as one line ("Steps of the practice: 5") that opens on a tap. Used where the steps are already walked
    /// one by one below, so the answer field is on the first screen instead of after a long list.
    /// </summary>
    public bool AlgorithmFolded
    {
        get => (bool)GetValue(AlgorithmFoldedProperty);
        set => SetValue(AlgorithmFoldedProperty, value);
    }

    private bool _algorithmOpened;

    private void OnStepsSummaryTapped(object? sender, TappedEventArgs? e)
    {
        _algorithmOpened = !_algorithmOpened;
        UiHaptics.Tick();
        ApplyFold();
        if (_algorithmOpened)
        {
            UiAnimations.SafeRevealLiteAsync(Steps, allowHidden: true).FireAndForget();
        }
    }

    private void ApplyFold()
    {
        if (StepsSummary is null || Steps is null)
        {
            return;
        }

        int count = Algorithm?.Cast<object>().Count() ?? 0;
        bool folded = AlgorithmFolded && count > 0;
        StepsSummary.IsVisible = folded;
        Steps.IsVisible = !folded || _algorithmOpened;
        StepsSummaryLabel.Text = AppStrings.TechniqueInstructions;
        StepsSummaryChevron.IconName = _algorithmOpened ? "ExpandLess" : "ExpandMore";
        SemanticProperties.SetDescription(StepsSummary, StepsSummaryLabel.Text);
    }

    public TechniquePageShell()
    {
        InitializeComponent();
        ApplyActionBar();
        ApplyLocalization();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        ApplyLocalization();
        ApplyHero();
        UserPreferences.Changed -= ApplyLocalization;
        UserPreferences.Changed += ApplyLocalization;
        if (Microsoft.Maui.Controls.Application.Current is { } app)
        {
            app.RequestedThemeChanged -= OnThemeChanged;
            app.RequestedThemeChanged += OnThemeChanged;
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        UserPreferences.Changed -= ApplyLocalization;
        if (Microsoft.Maui.Controls.Application.Current is { } app)
        {
            app.RequestedThemeChanged -= OnThemeChanged;
        }
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Dispatcher.Dispatch(ApplyHero);

    /// <summary>
    /// A plain card, as the practice's own card in the list: only its tile and icon take the colours of its group. The gradient banner
    /// it replaces was the loudest thing above the exercise.
    /// </summary>
    private void ApplyHero()
    {
        OnPropertyChanged(nameof(HasHero));
        bool dark = Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark;
        TechniqueFlavor flavor = TechniqueFlavors.Parse(HeroFlavor);
        HeroIconView.IconName = HeroIcon;

        if (TechniqueFlavors.Colors(flavor, dark) is { } colours)
        {
            Hero.Background = new SolidColorBrush(Color.FromArgb(dark ? "#282828" : "#FFFFFF"));
            HeroTile.BackgroundColor = Color.FromArgb(colours.Tile);
            HeroIconView.IconColor = Color.FromArgb(colours.Icon);
            StepsSummaryIcon.IconColor = Color.FromArgb(colours.Icon);
            Steps.BadgeTint = Color.FromArgb(colours.Tile);
            Steps.BadgeInk = Color.FromArgb(colours.Icon);
            return;
        }

        Hero.Background = new SolidColorBrush(Color.FromArgb(dark ? "#1E1E1E" : "#FFFFFF"));
        HeroTile.BackgroundColor = Color.FromArgb(dark ? "#1A2A3D" : "#D6EBFF");
        HeroIconView.ClearValue(PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView.IconColorProperty);
        Steps.ClearValue(PsychologyApp.Presentation.Shared.UI.Components.AlgorithmBoxView.BadgeTintProperty);
        Steps.ClearValue(PsychologyApp.Presentation.Shared.UI.Components.AlgorithmBoxView.BadgeInkProperty);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        SyncBodyBindingContext();
    }

    private static void OnBodyContentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not TechniquePageShell shell)
        {
            return;
        }

        shell.UpdateBodyHost(oldValue as View, newValue as View);
    }

    private void UpdateBodyHost(View? oldBody, View? newBody)
    {
        if (oldBody is not null)
        {
            BodyHost.Children.Remove(oldBody);
        }

        if (newBody is null)
        {
            return;
        }

        newBody.BindingContext = BindingContext;
        BodyHost.Children.Add(newBody);
    }

    private void SyncBodyBindingContext()
    {
        if (BodyContent is not null)
        {
            BodyContent.BindingContext = BindingContext;
        }

        if (FooterContent is not null)
        {
            FooterContent.BindingContext = BindingContext;
        }
    }

    private void ApplyLocalization()
    {
        TheoryText = AppStrings.TechniqueTheory;
        AlgorithmTitleText = AppStrings.TechniqueAlgorithm;
        FinishText = AppStrings.TechniqueFinish;
    }
}
