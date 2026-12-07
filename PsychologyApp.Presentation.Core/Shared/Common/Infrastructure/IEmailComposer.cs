namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Opens a draft in the user's email app. Throws <see cref="EmailComposerUnavailableException"/> if composing is unsupported.</summary>
public interface IEmailComposer
{
    Task ComposeAsync(string recipient, string subject, string body, string? attachmentPath = null);
}

public sealed class EmailComposerUnavailableException(Exception? innerException = null)
    : NotSupportedException("The platform does not support composing email.", innerException);
