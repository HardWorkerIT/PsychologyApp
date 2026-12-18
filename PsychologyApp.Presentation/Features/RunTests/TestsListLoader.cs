using System.Text.Json;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Serialization;
using PsychologyApp.Application.Tests;
using PsychologyApp.Application.Models;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Features;
using PsychologyApp.Presentation.Shared.Navigation;

namespace PsychologyApp.Presentation.Features.RunTests;

public sealed class TestsListLoader(
    IUserProgressService userProgressService,
    ITestCatalogService testCatalogService,
    TestRunCoordinator testRunCoordinator,
    IQuestionnaireResultDetailService detailService)
{
    public async Task<TestsListLoadResult> LoadItemsAsync(
        INavigationService navigationService,
        Func<TestItem, Task> handleSelectionAsync,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TestItem> items = await LoadCatalogItemsAsync(
            navigationService,
            handleSelectionAsync,
            cancellationToken);

        if (items.Count <= CatalogListPolicy.EagerProgressItemThreshold)
        {
            try
            {
                await EnrichProgressAsync(items, cancellationToken);
                return new TestsListLoadResult(items, ProgressDeferred: false);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Test definitions remain usable when the optional history lookup fails.
                BestEffort.Report(error);
            }
        }

        return new TestsListLoadResult(items, ProgressDeferred: true);
    }

    public async Task EnrichProgressAsync(
        IReadOnlyList<TestItem> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            return;
        }

        List<string> testIds = items
            .Select(item => item.TestId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        Task<IReadOnlyDictionary<string, TestResultDTO>> latestTask =
            userProgressService.GetLatestTestResultsAsync(testIds, cancellationToken);
        Task<IReadOnlyDictionary<string, int>> countsTask =
            userProgressService.GetTestResultCountsAsync(testIds, cancellationToken);
        await Task.WhenAll(latestTask, countsTask);

        IReadOnlyDictionary<string, TestResultDTO> latestByTestId = await latestTask;
        IReadOnlyDictionary<string, int> countsByTestId = await countsTask;

        foreach (TestItem item in items)
        {
            if (latestByTestId.TryGetValue(item.TestId, out TestResultDTO? latest))
            {
                string summary = ResolveSummary(item.AnalyzerId, latest);
                string date = latest.CompletedAt.ToLocalTime().ToString("d");
                item.LastResultSummary = AppStrings.TestLastResultDated(summary, date);
            }
            else
            {
                item.LastResultSummary = null;
            }

            item.HasMultipleResults = countsByTestId.TryGetValue(item.TestId, out int count) && count > 1;
        }
    }

    private string ResolveSummary(string? analyzerId, TestResultDTO latest)
    {
        // The short Lüscher summary was saved as colour names in the language of that day; the codes are rebuilt in today's.
        if (latest.TestId == TestIds.LuscherBrief && LuscherBriefNames(latest.DetailJson) is { } names)
        {
            return names;
        }

        if (latest.Score is int score)
        {
            if (analyzerId is TestIds.PochebutKeyedAnalyzer or TestIds.PcPtsd5)
            {
                analyzerId = TestScoreInterpreter.ResolveRecordedAnalyzer(analyzerId,
                    detailService.TryParse(latest.DetailJson));
            }

            string? mapped = TestScoreLabelMapper.GetSummary(analyzerId, score);
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }
        }

        return string.IsNullOrWhiteSpace(latest.Summary) ? "—" : latest.Summary;
    }

    private static string? LuscherBriefNames(string? detailJson)
    {
        if (string.IsNullOrWhiteSpace(detailJson))
        {
            return null;
        }

        try
        {
            LuscherBriefResultDetail? detail = JsonSerializer.Deserialize(detailJson, TestJsonSerializerContext.Default.LuscherBriefResultDetail);
            return ColourStrings.BriefSummary(detail?.First?.Code, detail?.Second?.Code);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<TestItem>> LoadCatalogItemsAsync(
        INavigationService navigationService,
        Func<TestItem, Task> handleSelectionAsync,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<TestDefinition> definitions = await testCatalogService.GetCatalogAsync(cancellationToken);
        List<TestItem> items = [];

        foreach (TestDefinition definition in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.TestId))
            {
                continue;
            }

            TestItem item = TestItemFactory.Create(definition, navigationService, testRunCoordinator);
            TestItem selected = item;
            item.TapCommand = new AsyncCommand(() => handleSelectionAsync(selected));
            item.OpenHistoryCommand = new AsyncCommand(() =>
                navigationService.GoToTestHistoryAsync(selected.TestId, selected.Title));
            item.RetakeCommand = new AsyncCommand(() =>
                testRunCoordinator.RetakeAsync(selected.TestId, testCatalogService, navigationService));

            items.Add(item);
        }

        return items;
    }
}
