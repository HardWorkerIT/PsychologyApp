using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Features.RunTechniqueSession;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;

public partial class TechniquesViewModel
{
    private bool _subscribedToTechniqueChanges;

    internal void SubscribeToTechniqueChanges()
    {
        if (_subscribedToTechniqueChanges)
        {
            return;
        }

        _techniqueMessenger.Subscribe(this, OnTechniqueMessage);
        _subscribedToTechniqueChanges = true;
    }

    internal void UnsubscribeFromTechniqueChanges()
    {
        _techniqueMessenger.Unsubscribe(this);
        _subscribedToTechniqueChanges = false;
    }

    private void OnTechniqueMessage(TechniqueMessage message) =>
        ApplyTechniqueMessageAsync(message).FireAndForget();

    public async Task RefreshOnAppearAsync()
    {
        bool firstAppearance = !_initialized;
        if (firstAppearance)
        {
            await EnsureInitializedAsync();
        }

        if (_initialized)
        {
            await RefreshDashboardOnAppearAsync(refreshRecommendation: !firstAppearance);
        }
    }
}
