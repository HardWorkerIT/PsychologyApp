using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.Communication;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;

namespace PsychologyApp.Presentation.Shared.Platform;

internal sealed class MauiPhoneCall : IPhoneCall
{
    public async Task<bool> TryDialAsync(string number)
    {
        try
        {
            if (PhoneDialer.Default.IsSupported)
            {
                PhoneDialer.Default.Open(number);
                return true;
            }
        }
        catch (Exception bestEffortError)
        {
            BestEffort.Report(bestEffortError);
        }

        try
        {
            return await Launcher.Default.OpenAsync($"tel:{number}");
        }
        catch (Exception bestEffortError)
        {
            BestEffort.Report(bestEffortError);
            return false;
        }
    }
}
