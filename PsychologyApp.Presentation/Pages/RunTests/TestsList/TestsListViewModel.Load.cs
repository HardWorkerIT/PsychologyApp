using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Pages.RunTests.TestsList;

public partial class TestsListViewModel
{
    private async Task HandleSelectionAsync(TestItem testItem) =>
        await _navigationService.GoToFindProblemAsync(
            testItem.Description,
            testItem.Algorithm,
            testItem.Comment,
            testItem.StartAsync,
            testItem.TestId);

    public async Task InitAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await Dispatcher.RunAsync(SetInit);
            await _databaseReadySignal.WaitAsync(cancellationToken);

            using CancellationTokenSource timeout = OperationCancellation.CreateMiddleTimeoutSource(_settings);
            using CancellationTokenSource load = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            TestsListLoadResult result = await _testsListLoader.LoadItemsAsync(
                _navigationService,
                HandleSelectionAsync,
                load.Token);

            await Dispatcher.RunAsync(() =>
            {
                load.Token.ThrowIfCancellationRequested();
                TestItemCollection.ReplaceRange(result.Items);
                _initialized = true;
                SetDone();
            });

            if (result.ProgressDeferred)
            {
                RefreshProgressAsync(result.Items).FireAndForget();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await Dispatcher.RunAsync(CancelProgress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TestsListViewModel init failed.");
            await Dispatcher.RunAsync(SetFail);
        }
    }

    private async Task RefreshProgressAsync(IReadOnlyList<TestItem> items)
    {
        await _progressGate.WaitAsync();
        try
        {
            await _testsListLoader.EnrichProgressAsync(items);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Test catalog progress refresh failed.");
        }
        finally
        {
            _progressGate.Release();
        }
    }
}
