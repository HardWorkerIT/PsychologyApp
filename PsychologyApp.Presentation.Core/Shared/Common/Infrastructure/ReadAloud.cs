using PsychologyApp.Presentation.Common;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>
/// Reads an article aloud with the phone's own speech engine, part by part (a long text in one go is cut off by some engines).
/// Only the app's own text is spoken: nothing the person wrote. Stops when the screen is left.
/// </summary>
public sealed class ReadAloud(IReadAloudSpeech speech)
{
    private CancellationTokenSource? _speaking;

    public bool IsSpeaking => _speaking is not null;

    public bool HasError { get; private set; }

    public event Action? Changed;

    public async Task ToggleAsync(IReadOnlyList<string> parts)
    {
        if (_speaking is not null)
        {
            Stop();
            return;
        }

        HasError = false;
        CancellationTokenSource speaking = new();
        _speaking = speaking;
        Changed?.Invoke();
        try
        {
            // The articles are read in the interface language: each language has its own text now.
            string language = AppLanguages.Normalize(AppStrings.Language);
            await speech.SpeakAsync(parts, language, speaking.Token);
        }
        catch (OperationCanceledException)
        {
            // Stopped by the person or by leaving the screen.
        }
        catch (Exception speechError)
        {
            if (ReferenceEquals(_speaking, speaking))
            {
                HasError = true;
            }

            BestEffort.Report(speechError);
        }
        finally
        {
            if (ReferenceEquals(_speaking, speaking))
            {
                _speaking = null;
                Changed?.Invoke();
            }

            speaking.Dispose();
        }
    }

    public void Stop()
    {
        CancellationTokenSource? speaking = _speaking;
        _speaking = null;
        speaking?.Cancel();
        Changed?.Invoke();
    }
}
