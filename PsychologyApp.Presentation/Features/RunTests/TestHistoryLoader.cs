using PsychologyApp.Domain.Colour.Enums;
﻿using PsychologyApp.Application.Models;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Tests;
using PsychologyApp.Presentation.Common;
using PsychologyApp.Presentation.Entities.Test;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Features.RunTests;

public sealed record TestHistoryLoadResult(
    IReadOnlyList<TestHistoryEntryItem> Entries,
    IReadOnlyList<TestScoreChartPoint> ChartPoints,
    int ChartDomainMin,
    int ChartDomainMax,
    string ChartSubtitle,
    string Title);

public sealed class TestHistoryLoader(
    TestTrendResolver trendResolver,
    IQuestionnaireResultDetailService detailService,
    LuscherDetailReader luscherDetailReader)
{
    // Off the UI thread: building the snapshot after each query would otherwise run there.
    public Task<TestHistoryLoadResult> LoadEntriesAsync(
        string testId,
        string fallbackTitle,
        IUserProgressService userProgressService,
        ITestCatalogService testCatalogService,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => LoadEntriesCoreAsync(testId, fallbackTitle, userProgressService, testCatalogService, cancellationToken), cancellationToken);

    private async Task<TestHistoryLoadResult> LoadEntriesCoreAsync(
        string testId,
        string fallbackTitle,
        IUserProgressService userProgressService,
        ITestCatalogService testCatalogService,
        CancellationToken cancellationToken = default)
    {
        Task<TestDefinition?> definitionTask = testCatalogService.GetByIdAsync(testId, cancellationToken);
        Task<IReadOnlyList<TestResultDTO>> historyTask =
            userProgressService.GetTestResultHistoryAsync(testId, 50, cancellationToken);

        await Task.WhenAll(definitionTask, historyTask).ConfigureAwait(false);

        TestDefinition? definition = await definitionTask.ConfigureAwait(false);
        string title = definition?.Title ?? fallbackTitle;
        ScoreDirection direction = definition?.ScoreDirection ?? ScoreDirection.None;
        TestKind kind = definition?.Kind ?? TestKind.Questionnaire;
        string? analyzerId = definition?.AnalyzerId ?? testId;
        bool shouldLoadTrend = TestScoreLabelMapper.ShouldLoadTrend(analyzerId)
            && kind is not (TestKind.LuscherBrief or TestKind.LuscherStandard);
        IReadOnlyList<TestResultDTO> history = await historyTask.ConfigureAwait(false);
        QuestionnaireResultDetail?[] details = kind == TestKind.Questionnaire
            ? history.Select(item => detailService.TryParse(item.DetailJson)).ToArray()
            : new QuestionnaireResultDetail?[history.Count];

        List<TestHistoryEntryItem> entries = [];
        List<TestResultDTO> trendHistory = [];
        for (int i = 0; i < history.Count; i++)
        {
            TestResultDTO item = history[i];
            QuestionnaireResultDetail? detail = details[i];
            string? recordedAnalyzer = TestScoreInterpreter.ResolveRecordedAnalyzer(analyzerId, detail?.AnalyzerId);
            TestResultDTO? older = i + 1 < history.Count ? history[i + 1] : null;
            bool canCompare = shouldLoadTrend && recordedAnalyzer == analyzerId;
            if (canCompare)
            {
                trendHistory.Add(item);
            }

            TestTrendKind trend = !canCompare || older is null
                || TestScoreInterpreter.ResolveRecordedAnalyzer(analyzerId, details[i + 1]?.AnalyzerId) != recordedAnalyzer
                ? TestTrendKind.None
                : trendResolver.Compare(item.Score, older.Score, direction);
            LuscherStandardResultDetail? standardDetail = kind == TestKind.LuscherStandard
                ? luscherDetailReader.TryParseStandard(item.DetailJson)
                : null;
            LuscherBriefResultDetail? briefDetail = kind == TestKind.LuscherBrief
                ? luscherDetailReader.TryParseBrief(item.DetailJson)
                : null;

            entries.Add(new TestHistoryEntryItem
            {
                DateText = item.CompletedAt.ToLocalTime().ToString("g"),
                SummaryText = ColourStrings.BriefSummary(briefDetail?.First?.Code, briefDetail?.Second?.Code) ?? ResolveHistorySummary(recordedAnalyzer, item),
                ScoreText = item.Score is int score
                    ? TestScoreLabelMapper.GetHistoryScore(recordedAnalyzer, score) ?? string.Empty
                    : string.Empty,
                TrendText = TestTrendComparer.ToLabel(trend),
                TrendKind = trend,
                Detail = detail,
                LuscherStandardDetail = standardDetail,
                LuscherBriefDetail = briefDetail,
                LuscherFirstPassTitle = AppStrings.TestsLuscherHistoryFirstPass,
                LuscherFirstPassText = FormatColorPass(standardDetail?.FirstPassColors),
                LuscherSecondPassTitle = AppStrings.TestsLuscherHistorySecondPass,
                LuscherSecondPassText = FormatColorPass(standardDetail?.Colors),
                LuscherBkText = standardDetail is null
                    ? string.Empty
                    : $"{AppStrings.LuscherSelfReflectionNote}{Environment.NewLine}{AppStrings.TestsLuscherHistoryBk(standardDetail.Bk)}",
                LuscherBriefFirstTitle = AppStrings.TestsFirstColor,
                LuscherBriefFirstText = FormatBriefColor(briefDetail?.First, ColourMeaningType.Wanted),
                LuscherBriefSecondTitle = AppStrings.TestsSecondColor,
                LuscherBriefSecondText = FormatBriefColor(briefDetail?.Second, ColourMeaningType.Unwanted),
                DurationText = detail is null ? string.Empty : AppStrings.TestResultDuration(detail.DurationSeconds)
            });
        }

        IReadOnlyList<TestScoreChartPoint> chartPoints = trendResolver.BuildChartPoints(trendHistory);
        IReadOnlyList<int> chartValues = chartPoints.Select(point => point.Score).ToList();
        (int chartDomainMin, int chartDomainMax) =
            TestScoreChartRangeResolver.ResolveDomain(definition?.AnalyzerId ?? testId, chartValues);
        string chartSubtitle = AppStrings.ResolveChartSubtitle(chartPoints.Count);
        return new TestHistoryLoadResult(entries, chartPoints, chartDomainMin, chartDomainMax, chartSubtitle, title);
    }

    private static string ResolveHistorySummary(string? analyzerId, TestResultDTO item)
    {
        if (item.Score is int score)
        {
            string? mapped = TestScoreLabelMapper.GetSummary(analyzerId, score);
            if (!string.IsNullOrWhiteSpace(mapped))
            {
                return mapped;
            }
        }

        return item.Summary;
    }

    private static string FormatColorPass(IReadOnlyList<LuscherStandardColorDetail>? colors) =>
        colors is null || colors.Count == 0
            ? string.Empty
            : string.Join(" → ", colors.Select(color => ColourStrings.NameOfCode(color.Code) ?? color.Name ?? color.Code));

    // Old saved colour interpretations were diagnostic in tone; history now shows only the selected colour and the reflection note.
    private static string FormatBriefColor(LuscherBriefColorDetail? color, ColourMeaningType meaningType)
    {
        if (color is null)
        {
            return string.Empty;
        }

        string name = ColourStrings.NameOfCode(color.Code) ?? color.Name ?? string.Empty;
        return meaningType == ColourMeaningType.Wanted
            ? $"{name}: {AppStrings.LuscherSelfReflectionNote}"
            : name;
    }
}
