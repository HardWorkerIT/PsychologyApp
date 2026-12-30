using Microsoft.Extensions.Logging;
using PsychologyApp.Application.Articles;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Models.Practice.Techniques;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using System.Windows.Input;
using PsychologyApp.Application.Models;
using PsychologyApp.Presentation.Entities.Technique;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;

public partial class TechniquesViewModel
{
    public ICommand ConstructorTapped { get; private set; } = default!;
    public ICommand StartTodayPracticeCommand { get; private set; } = default!;
    public ICommand FindPracticeCommand { get; private set; } = default!;
    public ICommand OpenCrisisHubCommand { get; private set; } = default!;
    public ICommand OpenExposureCommand { get; private set; } = default!;

    public ICommand OpenTraumaCommand { get; private set; } = default!;
    public ICommand LoadMoreCustomTechniquesCommand { get; private set; } = default!;

    private void WireCommands()
    {
        ConstructorTapped = new AsyncCommand(() => _navigationService.GoToDesignerAsync(-1));
        StartTodayPracticeCommand = new AsyncCommand(StartTodayPracticeAsync);
        FindPracticeCommand = new AsyncCommand(FindPracticeAsync);
        OpenCrisisHubCommand = new AsyncCommand(() => _navigationService.GoToCrisisHubAsync());
        OpenExposureCommand = new AsyncCommand(() => _navigationService.GoToExposureAsync());
        OpenTraumaCommand = new AsyncCommand(() => _navigationService.GoToArticleAsync(ArticleIds.TraumaStart));

        Cancel = new Command(CancelProgress);
        Reload = new AsyncCommand(async () =>
        {
            _databaseReadySignal.RequestRetry();
            await InitializeAsync(showLoadingOverlay: true);
            if (_initialized)
            {
                await RefreshDashboardOnAppearAsync(refreshRecommendation: false);
            }
        });
        LoadMoreCustomTechniquesCommand = new AsyncCommand(LoadMoreCustomTechniquesAsync);
    }

    private async Task StartTodayPracticeAsync()
    {
        if (await RouteToCrisisHubIfNeededAsync())
        {
            return;
        }

        await _navigationService.GoToTechniqueAsync(_todayTechniqueId);
    }

    private async Task FindPracticeAsync()
    {
        PracticeFinderChoice[] choices =
        [
            new(PracticeFinderNeed.Quick, AppStrings.PracticeFinderQuick),
            new(PracticeFinderNeed.EyesOpen, AppStrings.PracticeFinderEyesOpen),
            new(PracticeFinderNeed.NoBreathFocus, AppStrings.PracticeFinderNoBreath),
            new(PracticeFinderNeed.NoTyping, AppStrings.PracticeFinderNoTyping),
            new(PracticeFinderNeed.Public, AppStrings.PracticeFinderPublic),
            new(PracticeFinderNeed.BeforeConversation, AppStrings.PracticeFinderBeforeConversation, IsSituationBundle: true),
            new(PracticeFinderNeed.PassengerCommute, AppStrings.PracticeFinderPassengerCommute, IsSituationBundle: true),
            new(PracticeFinderNeed.BeforeSleep, AppStrings.PracticeFinderBeforeSleep, IsSituationBundle: true),
            new(PracticeFinderNeed.AfterConflict, AppStrings.PracticeFinderAfterConflict, IsSituationBundle: true),
            new(PracticeFinderNeed.Connection, AppStrings.PracticeFinderConnection, IsSituationBundle: true)
        ];

        if (!await ReloadSavedNextStepsAsync())
        {
            if (await RouteToCrisisHubIfNeededAsync())
            {
                return;
            }

            await _dialogService.ShowAsync(AppStrings.ErrorTitle, AppStrings.UnexpectedErrorMessage);
            return;
        }

        while (true)
        {
            if (await RouteToCrisisHubIfNeededAsync())
            {
                return;
            }

            List<DialogOptionItem> situationOptions = [new("personal-kit", AppStrings.InsightsTitle)];
            if (_savedNextSteps.Count == 0)
            {
                situationOptions.Add(new DialogOptionItem(ManageQuickActionsOptionId, AppStrings.NextStepSetup));
            }
            else
            {
                situationOptions.Add(DialogOptionItem.SectionHeader(AppStrings.NextStepTitle));
                situationOptions.AddRange(_savedNextSteps
                    .Select(step => new DialogOptionItem(GetSavedQuickActionOptionId(step), GetNextStepLabel(step))));
                situationOptions.Add(new DialogOptionItem(ManageQuickActionsOptionId, AppStrings.NextStepChange));
            }
            DialogOptionItem[] conditions = choices
                .Where(item => !item.IsSituationBundle)
                .Select(item => new DialogOptionItem(GetPracticeFinderNeedOptionId(item.Need), item.Label))
                .ToArray();
            situationOptions.Add(DialogOptionItem.ExpandableSection(
                AppStrings.PracticeFinderConditionsSection,
                conditions,
                previewOptionCount: 2));
            DialogOptionItem[] situations = choices
                .Where(item => item.IsSituationBundle)
                .Select(item => new DialogOptionItem(GetPracticeFinderNeedOptionId(item.Need), item.Label))
                .ToArray();
            situationOptions.Add(DialogOptionItem.ExpandableSection(
                AppStrings.PracticeFinderSituationsSection,
                situations,
                previewOptionCount: 2));

            DialogSelection<string> needSelection = await _dialogService.PickOptionStepAsync(
                AppStrings.PracticeFinderTitle,
                situationOptions,
                AppStrings.Cancel);
            if (needSelection.Value is not { } selectedNeedId)
            {
                return;
            }

            if (await RouteToCrisisHubIfNeededAsync())
            {
                return;
            }

            if (selectedNeedId == "personal-kit")
            {
                if (await OpenPersonalKitAsync())
                {
                    continue;
                }
                return;
            }

            if (selectedNeedId == ManageQuickActionsOptionId)
            {
                await ManageQuickActionsForCategoryAsync(AllQuickActionSteps, AppStrings.NextStepSetup);
                if (await RouteToCrisisHubIfNeededAsync())
                {
                    return;
                }
                if (!await ReloadSavedNextStepsAsync())
                {
                    await _dialogService.ShowAsync(AppStrings.ErrorTitle, AppStrings.UnexpectedErrorMessage);
                    return;
                }
                continue;
            }

            if (selectedNeedId.StartsWith(SavedQuickActionOptionPrefix, StringComparison.Ordinal))
            {
                string savedValue = selectedNeedId[SavedQuickActionOptionPrefix.Length..];
                if (Enum.TryParse(savedValue, out SavedNextStep selectedStep)
                    && Enum.IsDefined(selectedStep)
                    && _savedNextSteps.Contains(selectedStep))
                {
                    await OpenNextStepAsync(selectedStep);
                }
                return;
            }

            PracticeFinderChoice? choice = choices.FirstOrDefault(item =>
                string.Equals(GetPracticeFinderNeedOptionId(item.Need), selectedNeedId, StringComparison.Ordinal));
            if (choice is null)
            {
                return;
            }

            IReadOnlyList<TechniqueListEntry> suggestions;
            try
            {
                suggestions = await _techniqueListBuilder.FindSuitablePracticesAsync(choice.Need);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (await RouteToCrisisHubIfNeededAsync())
                {
                    return;
                }

                _logger.LogWarning("Failed to find suitable practices ({ExceptionType}).", exception.GetType().Name);
                await _dialogService.ShowAsync(AppStrings.ErrorTitle, AppStrings.UnexpectedErrorMessage);
                return;
            }

            if (await RouteToCrisisHubIfNeededAsync())
            {
                return;
            }

            if (suggestions.Count == 0)
            {
                await _dialogService.ShowAsync(AppStrings.PracticeFinderNoResultsTitle, AppStrings.PracticeFinderNoResultsBody);
                continue;
            }

            DialogSelection<string> selection = await _dialogService.PickOptionStepAsync(
                AppStrings.PracticeFinderResultsTitle,
                [
                    DialogOptionItem.SectionHeader(GetPracticeFinderMatchReason(choice.Need)),
                    .. suggestions.Select(CreatePracticeFinderOption)
                ],
                AppStrings.Back);
            if (selection.CancelledWithButton)
            {
                continue;
            }
            if (selection.Value is not { } selectedPracticeId)
            {
                return;
            }

            TechniqueListEntry? selectedPractice = suggestions.FirstOrDefault(entry =>
                string.Equals(entry.TechniqueId.ToString(), selectedPracticeId, StringComparison.Ordinal));
            if (selectedPractice is null || await RouteToCrisisHubIfNeededAsync())
            {
                return;
            }

            await _navigationService.GoToTechniqueAsync(selectedPractice.TechniqueId);
            return;
        }
    }

    private async Task<bool> OpenPersonalKitAsync()
    {
        IReadOnlyList<TechniqueListEntry> practices = [];
        try
        {
            practices = await _techniqueListBuilder.GetPersonalKitAsync();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            BestEffort.Report(error);
        }

        if (await RouteToCrisisHubIfNeededAsync())
        {
            return false;
        }

        var selection = await _dialogService.PickOptionStepAsync(AppStrings.InsightsTitle,
            [
                .. practices.Select(CreatePracticeFinderOption),
                new("anchors", AppStrings.AnchorThoughtsTitle),
                new("journal", AppStrings.JournalTitle, AppStrings.JournalThoughtRecords),
                new("insights", AppStrings.InsightsPracticesTitle)
            ], AppStrings.Back);
        if (selection.Value is not { } value || await RouteToCrisisHubIfNeededAsync())
        {
            return selection.CancelledWithButton;
        }

        switch (value)
        {
            case "anchors": await _navigationService.GoToAnchorThoughtsAsync(); break;
            case "journal": await _navigationService.GoToJournalAsync(); break;
            case "insights": await _navigationService.GoToInsightsAsync(); break;
            default:
                if (practices.FirstOrDefault(entry => entry.TechniqueId.ToString() == value) is { } practice)
                {
                    await _navigationService.GoToTechniqueAsync(practice.TechniqueId);
                }
                break;
        }
        return false;
    }

    private sealed record PracticeFinderChoice(PracticeFinderNeed Need, string Label, bool IsSituationBundle = false);

    private const string SavedQuickActionOptionPrefix = "saved-quick-action:";
    private const string ManageQuickActionsOptionId = "manage-quick-actions";

    private static readonly IReadOnlyList<SavedNextStep> AllQuickActionSteps =
        Enum.GetValues<SavedNextStep>();

    private static string GetSavedQuickActionOptionId(SavedNextStep step) =>
        $"{SavedQuickActionOptionPrefix}{step}";

    private static string GetPracticeFinderNeedOptionId(PracticeFinderNeed need) =>
        $"practice-need:{need}";

    private static DialogOptionItem CreatePracticeFinderOption(TechniqueListEntry entry) =>
        new(
            entry.TechniqueId.ToString(),
            entry.Title,
            entry.Subtitle,
            AppStrings.TechniqueDuration(entry.DurationMinutes));

    private static string GetPracticeFinderMatchReason(PracticeFinderNeed need) =>
        need switch
        {
            PracticeFinderNeed.Quick => AppStrings.PracticeFinderQuickMatchReason,
            PracticeFinderNeed.EyesOpen => AppStrings.PracticeFinderEyesOpenMatchReason,
            PracticeFinderNeed.NoBreathFocus => AppStrings.PracticeFinderNoBreathMatchReason,
            PracticeFinderNeed.NoTyping => AppStrings.PracticeFinderNoTypingMatchReason,
            PracticeFinderNeed.Public => AppStrings.PracticeFinderPublicMatchReason,
            PracticeFinderNeed.BeforeConversation => AppStrings.PracticeFinderBeforeConversationMatchReason,
            PracticeFinderNeed.PassengerCommute => AppStrings.PracticeFinderPassengerCommuteMatchReason,
            PracticeFinderNeed.BeforeSleep => AppStrings.PracticeFinderBeforeSleepMatchReason,
            PracticeFinderNeed.AfterConflict => AppStrings.PracticeFinderAfterConflictMatchReason,
            PracticeFinderNeed.Connection => AppStrings.PracticeFinderConnectionMatchReason,
            _ => string.Empty
        };

    private async Task<bool> ManageQuickActionsForCategoryAsync(
        IReadOnlyList<SavedNextStep> categorySteps,
        string categoryTitle)
    {
        int otherSavedCount = _savedNextSteps.Count(step => !categorySteps.Contains(step));
        int categoryCapacity = SavedNextStepCollection.MaximumCount - otherSavedCount;
        SavedNextStep[] savedInCategory = _savedNextSteps.Where(categorySteps.Contains).ToArray();
        if (categoryCapacity == 0 && savedInCategory.Length == 0)
        {
            await _dialogService.ShowAsync(
                AppStrings.NextStepTitle,
                AppStrings.NextStepLimitReached(SavedNextStepCollection.MaximumCount));
            return true;
        }

        DialogOptionItem[] options = categorySteps
            .Select(step => new DialogOptionItem(step.ToString(), GetNextStepLabel(step)))
            .ToArray();
        DialogSelection<IReadOnlyList<string>> selection = await _dialogService.PickMultipleOptionsAsync(
            categoryTitle,
            options,
            savedInCategory.Select(step => step.ToString()).ToArray(),
            categoryCapacity,
            count => otherSavedCount + count == 0
                ? AppStrings.NextStepPrompt
                : AppStrings.NextStepCapacity(otherSavedCount + count, SavedNextStepCollection.MaximumCount),
            AppStrings.NextStepSaveHint,
            AppStrings.NextStepRemoveHint,
            AppStrings.NextStepLimitReached(SavedNextStepCollection.MaximumCount),
            AppStrings.Save,
            AppStrings.Cancel);
        if (selection.Value is not { } selectedValues)
        {
            return selection.CancelledWithButton;
        }

        List<SavedNextStep> selectedInCategory = [];
        foreach (string value in selectedValues)
        {
            if (Enum.TryParse(value, out SavedNextStep step)
                && Enum.IsDefined(step)
                && categorySteps.Contains(step)
                && !selectedInCategory.Contains(step)
                && selectedInCategory.Count < categoryCapacity)
            {
                selectedInCategory.Add(step);
            }
        }

        List<SavedNextStep> orderedSteps = _savedNextSteps
            .Where(step => !categorySteps.Contains(step) || selectedInCategory.Contains(step))
            .ToList();
        orderedSteps.AddRange(selectedInCategory.Where(step => !orderedSteps.Contains(step)));
        if (orderedSteps.SequenceEqual(_savedNextSteps))
        {
            return true;
        }

        try
        {
            await _dashboardLoader.SetSavedNextStepsAsync(orderedSteps);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Failed to save quick actions ({ExceptionType}).", exception.GetType().Name);
            await _dialogService.ShowAsync(AppStrings.NextStepTitle, AppStrings.NextStepSaveFailed);
            return true;
        }

        ApplySavedNextSteps(orderedSteps);
        return true;
    }

    private async Task OpenNextStepAsync(SavedNextStep nextStep)
    {
        if (await RouteToCrisisHubIfNeededAsync())
        {
            return;
        }

        if (nextStep == SavedNextStep.MoodCheckIn)
        {
            await _navigationService.GoToJournalAsync();
            return;
        }

        if (GetTechniqueId(nextStep) is { } techniqueId)
        {
            await _navigationService.GoToTechniqueAsync(techniqueId);
        }
    }

    private void ApplySavedNextSteps(IReadOnlyList<SavedNextStep> nextSteps)
    {
        Interlocked.Increment(ref _savedNextStepsLoadVersion);
        _savedNextSteps = nextSteps.ToArray();
    }

    private async Task<bool> ReloadSavedNextStepsAsync()
    {
        int loadVersion = Interlocked.Increment(ref _savedNextStepsLoadVersion);
        try
        {
            IReadOnlyList<SavedNextStep> nextSteps = await _dashboardLoader.GetSavedNextStepsAsync();
            ApplyLoadedSavedNextSteps(nextSteps, loadVersion);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Failed to refresh saved quick actions before opening the picker ({ExceptionType}).", exception.GetType().Name);
            return false;
        }
    }

    private void ApplyLoadedSavedNextSteps(IReadOnlyList<SavedNextStep> nextSteps, int loadVersion)
    {
        if (Volatile.Read(ref _savedNextStepsLoadVersion) != loadVersion)
        {
            return;
        }

        _savedNextSteps = nextSteps.ToArray();
    }

    private async Task<bool> RouteToCrisisHubIfNeededAsync()
    {
        if (!await _clinicalCareService.ShouldRouteToCrisisHubAsync())
        {
            return false;
        }

        await _navigationService.GoToCrisisHubAsync();
        return true;
    }
}
