using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

/// <summary>The MAUI implementation of <see cref="IAppDispatcher"/>; runs work inline when no UI context exists.</summary>
internal sealed class MauiAppDispatcher : IAppDispatcher
{
    public Task RunAsync(Action action)
    {
        if (!IsUiContextAvailable())
        {
            action();
            return Task.CompletedTask;
        }

        return MainThread.InvokeOnMainThreadAsync(action);
    }

    public async Task RunAsync(Func<Task> action)
    {
        if (!IsUiContextAvailable())
        {
            await action();
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(action);
    }

    private static bool IsUiContextAvailable() =>
        Microsoft.Maui.Controls.Application.Current?.Dispatcher is not null;
}
