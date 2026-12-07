using Microsoft.Extensions.Logging;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features.RunTests;

namespace PsychologyApp.Presentation.Pages.RunTests.TestHistory;

public partial class TestHistoryViewModel
{
    private async Task LoadAsync()
    {
        int generation = Interlocked.Increment(ref _loadGeneration);
        try
        {
            SetInit();
            await _databaseReadySignal.WaitAsync();
            TestHistoryLoadResult result = await _historyLoader.LoadEntriesAsync(
                _testId,
                _testTitle,
                _userProgressService,
                _testCatalogService);

            await Dispatcher.RunAsync(() =>
            {
                if (generation != Volatile.Read(ref _loadGeneration))
                {
                    return;
                }

                _testTitle = result.Title;
                OnPropertyChanged(nameof(TestTitle));
                HistoryEntries.ReplaceRange(result.Entries);

                ChartPoints = result.ChartPoints;
                ChartDomainMin = result.ChartDomainMin;
                ChartDomainMax = result.ChartDomainMax;
                ChartSubtitle = result.ChartSubtitle;
                OnPropertyChanged(nameof(ChartPoints));
                OnPropertyChanged(nameof(ChartDomainMin));
                OnPropertyChanged(nameof(ChartDomainMax));
                OnPropertyChanged(nameof(ChartSubtitle));
                OnPropertyChanged(nameof(HasChart));
                OnPropertyChanged(nameof(HasEntries));
                SetDone();
            });
        }
        catch (Exception ex)
        {
            if (generation == Volatile.Read(ref _loadGeneration))
            {
                _logger.LogError(ex, "TestHistoryViewModel load failed for {TestId}.", _testId);
                await Dispatcher.RunAsync(SetFail);
            }
        }
    }
}
