using System.Windows.Input;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Widgets.BreathingPacer;

/// <summary>
/// A circle that breathes with the person: it grows while they breathe in, stays large while they hold, shrinks while they breathe out,
/// and its colour moves from warm to cool as the cycles pass. With reduced motion the circle stays still and only the words and counts change.
/// </summary>
public partial class BreathingPacerView : ContentView
{
    private const string AnimationName = "breathing";
    private const double HaloLagSeconds = 0.45;

    private const int ImmersiveStartDelayMs = 900;
    private const double MaxImmersiveSize = 390;

    public static readonly BindableProperty FullscreenCommandProperty = BindableProperty.Create(
        nameof(FullscreenCommand), typeof(ICommand), typeof(BreathingPacerView), null,
        propertyChanged: (bindable, _, _) => ((BreathingPacerView)bindable).UpdateFullscreenButton());

    /// <summary>Four in, six out instead of the square: the slow out-breath an article teaches, inside the article.</summary>
    public static readonly BindableProperty IsCalmProperty = BindableProperty.Create(
        nameof(IsCalm), typeof(bool), typeof(BreathingPacerView), false,
        propertyChanged: (bindable, _, newValue) => ((BreathingPacerView)bindable)._pattern = (bool)newValue ? BreathingPattern.Calm : BreathingPattern.Square);

    public bool IsCalm
    {
        get => (bool)GetValue(IsCalmProperty);
        set => SetValue(IsCalmProperty, value);
    }

    /// <summary>The rhythm to breathe with, for a practice that has its own (the cyclic sigh); set before the first start.</summary>
    public BreathingPattern Pattern
    {
        get => _pattern;
        set => _pattern = value;
    }

    public static readonly BindableProperty IsImmersiveProperty = BindableProperty.Create(
        nameof(IsImmersive), typeof(bool), typeof(BreathingPacerView), false,
        propertyChanged: (bindable, _, newValue) => ((BreathingPacerView)bindable).ApplyImmersive((bool)newValue));

    private BreathingPattern _pattern = BreathingPattern.Square;
    private BreathPhaseKind? _lastPhase;
    private CancellationTokenSource? _immersiveStartCts;
    private bool _running;
    private bool _sessionLayout;

    public BreathingPacerView()
    {
        InitializeComponent();
        SemanticProperties.SetDescription(CircleHost, AppStrings.BreathCircleLabel);
        ToggleButton.TapCommand = new Command(Toggle);
        FullscreenButton.BodyText = AppStrings.BreathFullscreen;
        SizeChanged += OnSizeChanged;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsVisible) && !IsVisible)
            {
                StopForHidden();
            }
        };
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ShowReady();
    }

    /// <summary>Asks the host to open the full-screen breathing page. The button shows only when the host gives a command.</summary>
    public ICommand? FullscreenCommand
    {
        get => (ICommand?)GetValue(FullscreenCommandProperty);
        set => SetValue(FullscreenCommandProperty, value);
    }

    /// <summary>The circle on its own: no card, a larger circle, the dark-theme colours on whatever dark page it sits on, and it starts by itself.</summary>
    public bool IsImmersive
    {
        get => (bool)GetValue(IsImmersiveProperty);
        set => SetValue(IsImmersiveProperty, value);
    }

    /// <summary>After every frame: how large the circle is (0.55 to 1) and its colour, so the page behind it can breathe too.</summary>
    public event Action<double, Color>? Rendered;

    private void UpdateFullscreenButton()
    {
        if (FullscreenCommand is not null)
        {
            FullscreenButton.TapCommand = FullscreenCommand;
        }

        FullscreenButton.IsVisible = FullscreenCommand is not null && !IsImmersive;
    }

    /// <summary>
    /// On the full-screen page the circle follows the width it is given: the halo, which grows past the circle when it is full, must stay inside
    /// the page, so a narrow screen gets a smaller circle instead of a clipped halo.
    /// </summary>
    private void FitCircleToWidth()
    {
        if (!IsImmersive)
        {
            return;
        }

        double host = Width > 0 ? Math.Min(Width, MaxImmersiveSize) : MaxImmersiveSize;
        double halo = host * 0.78;
        double circle = host * 0.68;
        CircleHost.WidthRequest = host;
        CircleHost.HeightRequest = host;
        Halo.WidthRequest = halo;
        Halo.HeightRequest = halo;
        Halo.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = halo / 2 };
        Circle.WidthRequest = circle;
        Circle.HeightRequest = circle;
        Circle.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = circle / 2 };
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (!_sessionLayout)
        {
            FitCircleToWidth();
            return;
        }

        double size = Math.Min(220, Width - Card.Padding.Left - Card.Padding.Right);
        if (size <= 8 || Math.Abs(size - CircleHost.WidthRequest) < 0.5)
        {
            return;
        }

        CircleHost.WidthRequest = CircleHost.HeightRequest = size;
        Circle.WidthRequest = Circle.HeightRequest = size - 8;
        Circle.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = (size - 8) / 2 };
    }

    internal void UseSessionLayout(string meta, string instruction)
    {
        _sessionLayout = true;
        Card.Margin = 0;
        Card.Shadow = new Shadow { Opacity = 0 };
        Card.Stroke = new SolidColorBrush(AppResources.ThemedColor("NeutralBorder", "InputBorderDark", Colors.Gray));
        Card.StrokeThickness = 1;
        Halo.IsVisible = false;
        Circle.BackgroundColor = Colors.Transparent;
        Circle.StrokeThickness = 2;
        Circle.Stroke = new SolidColorBrush(AppResources.ThemedColor("Primary", "PrimaryTextDark", Colors.Blue));
        ToggleButton.IsVisible = false;
        SessionCircleButton.IsVisible = true;
        CountLabel.FontSize = 20;
        SessionMeta.Text = meta;
        SessionMeta.IsVisible = true;
        SessionInstruction.Text = instruction;
        SessionInstruction.IsVisible = true;
        ShowReady();
    }

    internal void SetSessionProgress(string text, double progress)
    {
        SessionProgress.IsVisible = !string.IsNullOrEmpty(text);
        SessionStepLabel.Text = text;
        SessionStepBar.Progress = progress;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (IsVisible)
        {
            SafeAsync.Run(StartImmersiveAfterDelayAsync);
        }
    }

    private async Task StartImmersiveAfterDelayAsync()
    {
        if (!IsImmersive || _running || !IsVisible)
        {
            return;
        }

        CancellationTokenSource startCts = new();
        _immersiveStartCts?.Cancel();
        _immersiveStartCts = startCts;
        try
        {
            await Task.Delay(ImmersiveStartDelayMs, startCts.Token);
            if (!startCts.IsCancellationRequested && UiAnimations.CanAnimate(this) && IsImmersive && !_running && IsVisible)
            {
                Start();
            }
        }
        catch (OperationCanceledException)
        {
            // The view was unloaded or the person started/stopped the guide before the delay ended.
        }
        finally
        {
            if (ReferenceEquals(_immersiveStartCts, startCts))
            {
                _immersiveStartCts = null;
            }

            startCts.Dispose();
        }
    }

    private void OnUnloaded(object? sender, EventArgs e) => StopForHidden();

    private void StopForHidden()
    {
        CancelImmersiveStart();
        Stop();
        ShowReady();
    }

    private void CancelImmersiveStart()
    {
        _immersiveStartCts?.Cancel();
    }

    private void ApplyImmersive(bool immersive)
    {
        UpdateFullscreenButton();
        if (!immersive)
        {
            CancelImmersiveStart();
            return;
        }

        Card.Style = new Style(typeof(Border));
        Card.BackgroundColor = Colors.Transparent;
        Card.StrokeThickness = 0;
        Card.Padding = 0;
        Card.Margin = 0;
        ToggleButton.Variant = "Secondary";
        FitCircleToWidth();
        CountLabel.FontSize = 48;
        CycleLabel.TextColor = Color.FromArgb("#CCFFFFFF");
        Render(BreathingPattern.SmallScale, 0);
    }

    private void ShowReady()
    {
        PhaseLabel.Text = _sessionLayout ? AppStrings.BreathStart : string.Empty;
        CountLabel.Text = string.Empty;
        CycleLabel.IsVisible = !_sessionLayout;
        CycleLabel.Text = _sessionLayout ? string.Empty : AppStrings.BreathReady;
        ToggleButton.BodyText = AppStrings.BreathStart;
        SemanticProperties.SetDescription(SessionCircleButton, AppStrings.BreathStart);
        Render(BreathingPattern.SmallScale, 0);
    }

    private void OnSessionCircleClicked(object? sender, EventArgs e) => Toggle();

    private void Toggle()
    {
        CancelImmersiveStart();
        if (_running)
        {
            Stop();
            ShowReady();
            return;
        }

        Start();
    }

    private void Start()
    {
        _running = true;
        _lastPhase = null;
        ToggleButton.BodyText = AppStrings.BreathStop;
        SemanticProperties.SetDescription(SessionCircleButton, AppStrings.BreathStop);
        double total = _pattern.TotalSeconds;

        Animation animation = new(t => Update(t * total), 0, 1, Easing.Linear);
        animation.Commit(this, AnimationName, 16, (uint)(total * 1000), Easing.Linear, (_, cancelled) =>
        {
            if (!cancelled)
            {
                Finish();
            }
        });
    }

    private void Stop()
    {
        this.AbortAnimation(AnimationName);
        _running = false;
    }

    private void Update(double elapsed)
    {
        BreathPosition position = _pattern.At(elapsed);
        double scale = BreathingPattern.ScaleAt(position.Phase, position.Progress);
        // The halo follows the circle a moment later, so the breath has depth instead of one flat disc.
        BreathPosition trailing = _pattern.At(Math.Max(0, elapsed - HaloLagSeconds));
        Render(scale, _pattern.ProgressAt(elapsed), BreathingPattern.ScaleAt(trailing.Phase, trailing.Progress));
        CountLabel.Text = _sessionLayout ? AppStrings.BreathSeconds(position.SecondsLeft) : position.SecondsLeft.ToString();
        CycleLabel.Text = string.Format(AppStrings.BreathCycleFormat, position.Cycle, _pattern.Cycles);

        if (_lastPhase != position.Phase.Kind)
        {
            _lastPhase = position.Phase.Kind;
            string name = PhaseName(position.Phase.Kind);
            PhaseLabel.Text = name;
            SemanticScreenReader.Announce(name);
            Tick();
        }
    }

    private void Render(double scale, double calm, double? haloScale = null)
    {
        if (_sessionLayout)
        {
            Circle.Scale = !_running || ReduceMotion.IsEnabled ? 1 : 0.75 + scale * 0.25;
            return;
        }

        bool dark = IsImmersive || Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark;
        (byte r, byte g, byte b) = IsImmersive ? BreathingColors.ImmersiveAt(calm) : BreathingColors.At(calm, dark);
        Color color = Color.FromRgb(r, g, b);
        double alpha = BreathingColors.AlphaAt(scale);
        Color text = Color.FromArgb(BreathingColors.TextHex(dark));

        PhaseLabel.TextColor = text;
        CountLabel.TextColor = text;

        // Reduced motion keeps the circle at a steady middle size; the words and counts still carry the rhythm.
        double shown = ReduceMotion.IsEnabled ? 0.8 : scale;
        Circle.Scale = shown;
        Circle.BackgroundColor = color.WithAlpha((float)alpha);
        Halo.Scale = (ReduceMotion.IsEnabled ? 0.8 : haloScale ?? scale) * 1.18;
        Halo.BackgroundColor = color.WithAlpha(0.22f);
        Rendered?.Invoke(scale, color);
    }

    private void Finish()
    {
        _running = false;
        PhaseLabel.Text = string.Empty;
        CountLabel.Text = string.Empty;
        CycleLabel.IsVisible = true;
        CycleLabel.Text = AppStrings.BreathDone;
        ToggleButton.BodyText = AppStrings.BreathAgain;
        SemanticProperties.SetDescription(SessionCircleButton, AppStrings.BreathAgain);
        Render(BreathingPattern.SmallScale, 1);
        Tick();
    }

    private static string PhaseName(BreathPhaseKind kind) => kind switch
    {
        BreathPhaseKind.Inhale => AppStrings.BreathInhale,
        BreathPhaseKind.TopUp => AppStrings.BreathTopUp,
        BreathPhaseKind.Exhale => AppStrings.BreathExhale,
        _ => AppStrings.BreathHold
    };

    private static void Tick() => UiHaptics.Tick();
}
