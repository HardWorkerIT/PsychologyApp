using PsychologyApp.Application.Models.Practice;
using PsychologyApp.Application.Recommendations;
using PsychologyApp.Application.UserProgress;
using PsychologyApp.Domain.Practice;
using PsychologyApp.Presentation.Features.RunTechniqueSession.Index;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Entities.Technique;
using PsychologyApp.Presentation.Shared.Navigation;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession;

public sealed class TechniqueListLayout
{
    public required bool IsGrouped { get; init; }
    public required IReadOnlyList<TechniqueItem> StaticItems { get; init; }
    public required IReadOnlyList<TechniqueItem> CustomItems { get; init; }
    public required object ItemsSource { get; init; }
    public required IReadOnlyList<TechniqueGroup> Groups { get; init; }
}
public sealed class TechniqueListBuilder(
    IUserProgressService userProgressService,
    TechniqueCatalogGateway techniqueCatalog)
{
    internal async Task<IReadOnlyList<TechniqueListEntry>> FindSuitablePracticesAsync(
        PracticeFinderNeed need,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TechniqueListEntry> entries = await techniqueCatalog.GetBuiltInListEntriesAsync(cancellationToken);
        var history = need == PracticeFinderNeed.Connection ? null : await LoadIntensityAsync(cancellationToken);
        return PracticeFinderRecommendation.FindSuitablePractices(need, entries, history);
    }

    internal async Task<IReadOnlyList<TechniqueListEntry>> GetPersonalKitAsync()
    {
        var history = await LoadIntensityAsync(CancellationToken.None);
        if (history.Count == 0)
        {
            return [];
        }

        var entries = await techniqueCatalog.GetBuiltInListEntriesAsync(CancellationToken.None);
        return PracticeFinderRecommendation.PersonalKit(entries, history);
    }

    private async Task<IReadOnlyList<PsychologyApp.Application.Models.PracticeIntensitySample>> LoadIntensityAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            return await userProgressService.GetRecentPracticeIntensityAsync(
                TodayRecommendationContextBuilder.SessionHistoryLimit, cancellationToken) ?? [];
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            BestEffort.Report(error);
            return [];
        }
    }

    public async Task<IReadOnlyList<TechniqueItem>> BuildStaticItemsAsync(
        INavigationService navigationService,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TechniqueListEntry> entries =
            await techniqueCatalog.GetBuiltInListEntriesAsync(cancellationToken);
        string[] keys = entries.Select(entry => Enum.GetName(entry.TechniqueId) ?? entry.TechniqueId.ToString()).ToArray();

        Task<IReadOnlyDictionary<string, DateTime>> lastPracticeDatesTask =
            userProgressService.GetLastPracticeDatesAsync(keys, cancellationToken);
        Task<IReadOnlySet<string>> draftKeysTask =
            userProgressService.GetSessionDraftKeysAsync(keys, cancellationToken);

        await Task.WhenAll(lastPracticeDatesTask, draftKeysTask);

        IReadOnlyDictionary<string, DateTime> lastPracticeDates = await lastPracticeDatesTask;
        IReadOnlySet<string> draftKeys = await draftKeysTask;

        List<TechniqueItem> items = new(entries.Count);

        for (int i = 0; i < entries.Count; i++)
        {
            TechniqueListEntry entry = entries[i];
            string key = keys[i];
            DateTime? lastPracticeDate = lastPracticeDates.TryGetValue(key, out DateTime lastPractice)
                ? lastPractice
                : null;
            string durationText = AppStrings.TechniqueDuration(entry.DurationMinutes);
            string theme = draftKeys.Contains(key) ? AppStrings.TechniqueContinueBadge : entry.Theme;

            items.Add(new TechniqueItem
            {
                Number = entry.Number,
                // Only a practice already done says so: "Not tried yet" on nearly every card was noise.
                Date = lastPracticeDate is null
                    ? string.Empty
                    : AppStrings.TechniqueLastPractice(lastPracticeDate.Value.ToLocalTime().ToString("d")),
                IconName = entry.Icon,
                DurationText = durationText,
                MetaText = AppStrings.TechniqueMetaLine(durationText, theme),
                Title = entry.Title,
                Subtitle = entry.Subtitle,
                Theme = theme,
                Author = entry.Author,
                Flavor = TechniqueFlavors.For(entry.TechniqueId).ToString(),
                Active = true,
                TapCommand = new AsyncCommand(() => navigationService.GoToTechniqueAsync(entry.TechniqueId))
            });
        }

        return items;
    }

    public IReadOnlyList<TechniqueItem> MapCustomItems(
        IEnumerable<TechniqueDTO> techniques,
        INavigationService navigationService) =>
        techniques.Select(item => new TechniqueItem
        {
            Id = item.TechniqueId,
            Number = AppStrings.PracticeCustomTechniqueNumber(item.TechniqueId),
            Date = item.Date,
            Image = item.Image,
            IconName = "Build",
            Title = item.Header,
            Subtitle = item.Description,
            Theme = item.Subject,
            MetaText = item.Subject ?? string.Empty,
            Author = item.Author,
            Active = true,
            TapCommand = new AsyncCommand(() => navigationService.GoToCreatedAsync(item.TechniqueId))
        }).ToList();

    public TechniqueListLayout BuildLayout(
        IReadOnlyList<TechniqueItem> staticItems,
        IReadOnlyList<TechniqueItem> customItems,
        string customGroupLabel)
    {
        if (customItems.Count > 0)
        {
            TechniqueGroup[] groups =
            [
                new TechniqueGroup(string.Empty, staticItems),
                new TechniqueGroup(customGroupLabel, customItems)
            ];
            return new TechniqueListLayout
            {
                IsGrouped = true,
                StaticItems = staticItems,
                CustomItems = customItems,
                Groups = groups,
                ItemsSource = groups
            };
        }

        return new TechniqueListLayout
        {
            IsGrouped = false,
            StaticItems = staticItems,
            CustomItems = customItems,
            Groups = [],
            ItemsSource = new ObservableCollection<TechniqueItem>(staticItems)
        };
    }
}
