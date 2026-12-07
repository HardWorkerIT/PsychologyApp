using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Features.RunTechniqueSession;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.TechniqueDesigner;

public partial class DesignerViewModel
{
    private async Task InitAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_techniqueId <= 0)
            {
                await Dispatcher.RunAsync(() =>
                {
                    _initialized = true;
                    SetDone();
                    RaiseSaveCanExecuteChanged();
                });
                return;
            }

            await Dispatcher.RunAsync(SetInit);

            DesignerTechniqueForm? form = await _techniqueOperations.LoadFormAsync(
                _techniqueId,
                _techniqueService,
                cancellationToken);

            if (form is null)
            {
                await Dispatcher.RunAsync(() =>
                {
                    SetFail();
                    RaiseSaveCanExecuteChanged();
                });
                _toastService.ShortToast(AppStrings.DesignerLoadError);
                return;
            }

            await Dispatcher.RunAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                ApplyForm(form);
                _savedForm = CaptureForm();
                _initialized = true;
                SetDone();
                RaiseSaveCanExecuteChanged();
            });
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.RunAsync(() =>
            {
                SetFail();
                RaiseSaveCanExecuteChanged();
            });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to load technique for designer.");
            await Dispatcher.RunAsync(() =>
            {
                SetFail();
                RaiseSaveCanExecuteChanged();
            });
            _toastService.ShortToast(AppStrings.DesignerLoadError);
        }
    }

    private void RaiseSaveCanExecuteChanged() =>
        (ExecuteTechnique as AsyncCommand)?.RaiseCanExecuteChanged();
}
