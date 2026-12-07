using PsychologyApp.Presentation.Shared.Platform;

namespace PsychologyApp.Presentation.Shared.Common;

/// <summary>Haptic feedback for controls created by XAML.</summary>
public static class UiHaptics
{
    public static void Tick() => MauiUiHaptics.Instance.Tick();

    internal static void EntryAdded() => MauiUiHaptics.Instance.EntryAdded();

    internal static void Milestone() => MauiUiHaptics.Instance.Milestone();

    internal static void PerformClick() => MauiUiHaptics.PerformClick();
}
