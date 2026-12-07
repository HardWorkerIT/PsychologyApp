using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.Communication;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiEmailComposer : IEmailComposer
{
    public async Task ComposeAsync(string recipient, string subject, string body, string? attachmentPath = null)
    {
        EmailMessage draft = new()
        {
            To = [recipient],
            Subject = subject,
            Body = body
        };
        if (attachmentPath is not null)
        {
            draft.Attachments = [new EmailAttachment(attachmentPath)];
        }

        try
        {
            await Email.Default.ComposeAsync(draft);
        }
        catch (FeatureNotSupportedException error)
        {
            throw new EmailComposerUnavailableException(error);
        }
    }
}
