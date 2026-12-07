using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiUiHaptics : IUiHaptics
{
    internal static MauiUiHaptics Instance { get; } = new();

    private MauiUiHaptics()
    {
    }

    internal static void PerformClick() => HapticFeedback.Default.Perform(HapticFeedbackType.Click);

    public void Tick()
    {
        try
        {
            if (HapticFeedback.Default.IsSupported)
            {
                PerformClick();
            }
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or PermissionException)
        {
            // Controls remain usable without haptic feedback.
        }
    }

    public void EntryAdded() => PerformCelebration(HapticFeedbackType.Click);

    public void Milestone() => PerformCelebration(HapticFeedbackType.LongPress);

    private static void PerformCelebration(HapticFeedbackType type)
    {
        try
        {
            HapticFeedback.Default.Perform(type);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Celebration haptic skipped ({ex.GetType().Name}).");
        }
    }
}
