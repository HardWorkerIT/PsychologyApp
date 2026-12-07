using Microsoft.Maui.Storage;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiAppLockPreferences : IAppLockPreferences
{
    private const string EnabledKey = "AppLockEnabled";

    public bool? GetEnabled() =>
        Preferences.Default.ContainsKey(EnabledKey) ? Preferences.Default.Get(EnabledKey, false) : null;

    public void SetEnabled(bool enabled) => Preferences.Default.Set(EnabledKey, enabled);
}
