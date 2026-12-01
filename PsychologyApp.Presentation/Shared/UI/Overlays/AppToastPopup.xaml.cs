using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Devices;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Shared.UI.Overlays;

public partial class AppToastPopup : Popup
{
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AppToastPopup(string message, AppToastKind kind = AppToastKind.Info)
    {
        InitializeComponent();
        MessageLabel.Text = message;
        ApplyKind(kind);
        ApplyHostSize();
        Loaded += OnLoaded;
    }

    public Task WaitUntilReadyAsync() => _ready.Task;

    public void PrepareEnterAnimation() => UiAnimations.PrepareForToastPop(ToastCardHost);

    public Task AnimateInAsync() => UiAnimations.AnimateToastPopInAsync(ToastCardHost);

    public Task AnimateOutAsync() => UiAnimations.AnimateToastPopOutAsync(ToastCardHost);

    public async Task DismissAsync()
    {
        try
        {
            await AnimateOutAsync();
        }
        finally
        {
            await CloseAsync();
        }
    }

    private void OnLoaded(object? sender, EventArgs e) => SafeAsync.Run(LoadedAsync);

    private async Task LoadedAsync()
    {
        try
        {
            SemanticScreenReader.Default.Announce(MessageLabel.Text);
            PrepareEnterAnimation();
            await AnimateInAsync();
        }
        finally
        {
            // Whoever awaits the popup being ready must not hang if an animation step throws.
            _ready.TrySetResult();
        }
    }

    private void ApplyHostSize()
    {
        // A popup must follow the app window, especially in split-screen and resizable windows.
        if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()
            is { Height: > 0, Width: > 0 } window)
        {
            ToastHost.HeightRequest = window.Height;
            ToastHost.WidthRequest = window.Width;
            return;
        }

        DisplayInfo display = DeviceDisplay.MainDisplayInfo;
        ToastHost.HeightRequest = display.Height / display.Density;
        ToastHost.WidthRequest = display.Width / display.Density;
    }

    private void ApplyKind(AppToastKind kind)
    {
        ResourceDictionary resources = Microsoft.Maui.Controls.Application.Current!.Resources;

        (string iconName, Color lightColor, Color darkColor) = kind switch
        {
            AppToastKind.Success => ("CheckCircle", (Color)resources["Success"], (Color)resources["SuccessDark"]),
            AppToastKind.Error => ("ErrorOutline", (Color)resources["Danger"], (Color)resources["DangerDark"]),
            _ => ("Info", (Color)resources["Primary"], (Color)resources["Primary"]),
        };

        ToastIcon.IconName = iconName;
        ToastIcon.SetAppThemeColor(
            PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView.IconColorProperty,
            lightColor,
            darkColor);
        AccentBar.SetAppThemeColor(Border.BackgroundColorProperty, lightColor, darkColor);
    }
}
