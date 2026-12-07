using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Services.Dialogs;

namespace PsychologyApp.Presentation.Features.SendReviewForm;

public partial class FormViewModel
{
    private async Task OpenEmailComposerAsync(string messageText, string recipient)
    {
        try
        {
            await _emailComposer.ComposeAsync(recipient, AppStrings.ReviewEmailSubject, messageText);
        }
        catch (EmailComposerUnavailableException)
        {
            await _dialogService.ShowAsync(null, AppStrings.ReviewEmailNotSupported);
        }
        catch (Exception)
        {
            await _dialogService.ShowAsync(null, AppStrings.ReviewEmailFailed);
        }
    }

}
