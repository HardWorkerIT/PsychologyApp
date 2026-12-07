namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

public interface IAppLockPreferences
{
    /// <summary>Returns null until a lock preference has been saved.</summary>
    bool? GetEnabled();

    void SetEnabled(bool enabled);
}
