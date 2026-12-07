namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Composes the local log file paths under a platform-provided app data directory.</summary>
public static class AppLogFiles
{
    /// <summary>Release writes warnings and errors here; the person can share it from the data screen.</summary>
    public static string ErrorLogPath(string appDataDirectory) =>
        Path.Combine(appDataDirectory, "logs", "app-errors.log");

    /// <summary>Debug writes everything here.</summary>
    public static string DebugLogPath(string appDataDirectory) =>
        Path.Combine(appDataDirectory, "logs", "app-debug.log");
}
