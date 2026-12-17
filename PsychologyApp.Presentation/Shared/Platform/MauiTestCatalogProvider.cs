using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Abstractions.Integration;
using PsychologyApp.Application.Models.Tests;
using PsychologyApp.Application.Tests;
using PsychologyApp.Presentation.Shared.Abstractions;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Shared.Platform;

public sealed class MauiTestCatalogProvider(ITestAssetReader assetReader, ILogger<MauiTestCatalogProvider> logger)
    : ITestCatalogProvider
{
    private const string BeckPath = "tests/beck.json";
    private const string Pss10Path = "tests/pss10.json";
    private const string RsesPath = "tests/rses.json";
    private const string PreferenceProfile16Path = "tests/preferences16.json";
    private const string BigFivePath = "tests/bigfive.json";
    private const string Asrs6Path = "tests/asrs6.json";
    private const string SelfReflectionPath = "tests/selfreflection.json";
    private const string LuscherPath = "tests/luscher.json";
    private const string QuestionnairesPath = "tests/questionnaires.json";

    public async Task<IReadOnlyList<TestDefinition>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        List<TestDefinition> items = [];
        string language = AppStrings.Language;

        await LoadGroupedQuestionnaireAsync(BeckPath, items, language, cancellationToken).ConfigureAwait(false);
        await LoadGroupedQuestionnaireAsync(Pss10Path, items, language, cancellationToken).ConfigureAwait(false);
        await LoadGroupedQuestionnaireAsync(RsesPath, items, language, cancellationToken).ConfigureAwait(false);
        await LoadGroupedQuestionnaireAsync(PreferenceProfile16Path, items, language, cancellationToken).ConfigureAwait(false);
        await LoadSimpleQuestionnairesAsync(BigFivePath, items, language, cancellationToken).ConfigureAwait(false);
        await LoadGroupedQuestionnaireAsync(Asrs6Path, items, language, cancellationToken).ConfigureAwait(false);
        await LoadLuscherAsync(items, language, cancellationToken).ConfigureAwait(false);
        await LoadSimpleQuestionnairesAsync(SelfReflectionPath, items, language, cancellationToken).ConfigureAwait(false);
        await LoadQuestionnairesAsync(items, language, cancellationToken).ConfigureAwait(false);

        if (items.Count == 0)
        {
            logger.LogError("Embedded test catalog is empty after loading all assets.");
            throw new InvalidOperationException("Embedded test catalog is empty.");
        }

        return items;
    }

    private async Task LoadGroupedQuestionnaireAsync(
        string assetPath,
        List<TestDefinition> items,
        string language,
        CancellationToken cancellationToken)
    {
        ParseResult<JsonGroupedQuestionnaireDefinition>? parseResult =
            await DeserializeGroupedQuestionnaireAsync(assetPath, language, cancellationToken)
                .ConfigureAwait(false);

        if (parseResult is null)
        {
            return;
        }

        ParseResult<TestDefinition> definition = TestCatalogParser.ParseGroupedQuestionnaire(parseResult.Value!);
        if (definition.IsSuccess)
        {
            items.Add(definition.Value!);
        }
        else
        {
            logger.LogWarning("Skipped grouped test asset {AssetPath}: {Error}", assetPath, definition.Error);
        }
    }

    private async Task LoadLuscherAsync(List<TestDefinition> items, string language, CancellationToken cancellationToken)
    {
        ParseResult<List<JsonNavigationTestDefinition>>? parseResult =
            await DeserializeNavigationTestsAsync(LuscherPath, language, cancellationToken)
                .ConfigureAwait(false);

        if (parseResult is null || !parseResult.IsSuccess || parseResult.Value is null)
        {
            return;
        }

        items.AddRange(TestCatalogParser.ParseLuscherDefinitions(parseResult.Value));
    }

    private Task LoadQuestionnairesAsync(List<TestDefinition> items, string language, CancellationToken cancellationToken) =>
        LoadSimpleQuestionnairesAsync(QuestionnairesPath, items, language, cancellationToken);

    private async Task LoadSimpleQuestionnairesAsync(
        string assetPath,
        List<TestDefinition> items,
        string language,
        CancellationToken cancellationToken)
    {
        ParseResult<List<JsonSimpleQuestionnaireDefinition>>? parseResult =
            await DeserializeSimpleQuestionnairesAsync(assetPath, language, cancellationToken)
                .ConfigureAwait(false);

        if (parseResult is null || !parseResult.IsSuccess || parseResult.Value is null)
        {
            return;
        }

        items.AddRange(TestCatalogParser.ParseSimpleQuestionnaires(parseResult.Value));
    }

    private async Task<ParseResult<JsonGroupedQuestionnaireDefinition>?> DeserializeGroupedQuestionnaireAsync(
        string assetPath,
        string language,
        CancellationToken cancellationToken)
    {
        try
        {
            await using Stream stream = await assetReader.OpenAsync(assetPath, cancellationToken, language).ConfigureAwait(false);
            ParseResult<JsonGroupedQuestionnaireDefinition> result =
                await TestCatalogParser.DeserializeGroupedQuestionnaireAsync(stream, cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                logger.LogWarning("Failed to parse test asset {AssetPath}: {Error}", assetPath, result.Error);
                return null;
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to load test asset {AssetPath}", assetPath);
            return null;
        }
    }

    private async Task<ParseResult<List<JsonNavigationTestDefinition>>?> DeserializeNavigationTestsAsync(
        string assetPath,
        string language,
        CancellationToken cancellationToken)
    {
        try
        {
            await using Stream stream = await assetReader.OpenAsync(assetPath, cancellationToken, language).ConfigureAwait(false);
            ParseResult<List<JsonNavigationTestDefinition>> result =
                await TestCatalogParser.DeserializeNavigationTestsAsync(stream, cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                logger.LogWarning("Failed to parse test asset {AssetPath}: {Error}", assetPath, result.Error);
                return null;
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to load test asset {AssetPath}", assetPath);
            return null;
        }
    }

    private async Task<ParseResult<List<JsonSimpleQuestionnaireDefinition>>?> DeserializeSimpleQuestionnairesAsync(
        string assetPath,
        string language,
        CancellationToken cancellationToken)
    {
        try
        {
            await using Stream stream = await assetReader.OpenAsync(assetPath, cancellationToken, language).ConfigureAwait(false);
            ParseResult<List<JsonSimpleQuestionnaireDefinition>> result =
                await TestCatalogParser.DeserializeSimpleQuestionnairesAsync(stream, cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                logger.LogWarning("Failed to parse test asset {AssetPath}: {Error}", assetPath, result.Error);
                return null;
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to load test asset {AssetPath}", assetPath);
            return null;
        }
    }
}
