using Microsoft.Maui.Media;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiReadAloudSpeech : IReadAloudSpeech
{
    public async Task SpeakAsync(IReadOnlyList<string> parts, string language, CancellationToken cancellationToken)
    {
        Task<IEnumerable<Locale>> localesTask = TextToSpeech.Default.GetLocalesAsync();
        // The native lookup cannot be cancelled. Observe a late failure even if the screen has stopped waiting.
        _ = localesTask.ContinueWith(
            static task => { _ = task.Exception; },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        Locale? locale = (await localesTask.WaitAsync(cancellationToken))
            .FirstOrDefault(candidate => candidate.Language.StartsWith(language, StringComparison.OrdinalIgnoreCase));
        SpeechOptions options = new() { Locale = locale };
        foreach (string part in parts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await TextToSpeech.Default.SpeakAsync(part, options, cancellationToken);
        }
    }
}
