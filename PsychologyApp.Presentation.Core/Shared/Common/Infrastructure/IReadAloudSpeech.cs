namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

public interface IReadAloudSpeech
{
    Task SpeakAsync(IReadOnlyList<string> parts, string language, CancellationToken cancellationToken);
}
