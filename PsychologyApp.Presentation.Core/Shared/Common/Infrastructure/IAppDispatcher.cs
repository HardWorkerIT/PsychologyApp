namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>
/// Runs work on the UI thread. A port, so MAUI-free code (and the tests) can marshal to the UI without depending on
/// <c>Microsoft.Maui.ApplicationModel.MainThread</c>. Implementations run the work inline when no UI context exists.
/// </summary>
public interface IAppDispatcher
{
    Task RunAsync(Action action);

    Task RunAsync(Func<Task> action);
}
