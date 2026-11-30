using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using PsychologyApp.Presentation.Entities.FilterChip;
using PsychologyApp.Presentation.Entities.Technique;
using PsychologyApp.Presentation.Features.RunTechniqueSession;
using PsychologyApp.Presentation.Shared.Common;

namespace PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;

public partial class TechniquesViewModel
{
    private const string AllCategories = "";
    private List<TechniqueItem>? _staticItemsAll;
    private TechniqueItem[] _mixedStaticItems = [];
    private TechniqueGroup? _customGroup;
    private string _catalogQuery = string.Empty;
    private string _selectedCategory = AllCategories;

    public ObservableCollection<FilterChipTabItem> CatalogFilters { get; } = [];
    public ICommand SelectCatalogFilterCommand => _selectCatalogFilterCommand ??= new Command<string>(SelectCatalogFilter);
    private ICommand? _selectCatalogFilterCommand;

    public string CatalogSearchPlaceholder => AppStrings.PracticeCatalogSearch;
    public string CatalogNoResultsText => AppStrings.PracticeCatalogNoResults;
    public bool IsSearchingCatalog => !string.IsNullOrWhiteSpace(CatalogQuery);
    public bool IsBrowsingCatalog => !IsSearchingCatalog && _selectedCategory == AllCategories;
    public bool HasNoCatalogResults => !IsBrowsingCatalog && !TechniqueGroups.Any(group => group.Count > 0)
        && (!IsSearchingCatalog || !_hasMoreCustomTechniques || _selectedCategory != AllCategories);

    public string CatalogQuery
    {
        get => _catalogQuery;
        set
        {
            if (!SetProperty(ref _catalogQuery, value ?? string.Empty))
            {
                return;
            }

            RefreshCatalogFilter();
        }
    }

    private void BuildCatalogFilters()
    {
        CatalogFilters.Clear();
        AddFilter(AllCategories, AppStrings.ArticlesFilterAll);
        foreach (TechniqueFlavor flavor in new[] { TechniqueFlavor.Body, TechniqueFlavor.Mind, TechniqueFlavor.Heart, TechniqueFlavor.Action })
        {
            AddFilter(flavor.ToString(), SectionTitle(flavor));
        }
    }

    private void AddFilter(string key, string title) =>
        CatalogFilters.Add(new FilterChipTabItem { Key = key, Title = title, IsSelected = key == _selectedCategory });

    private void SelectCatalogFilter(string? key)
    {
        FilterChipTabItem? selectedFilter = CatalogFilters.FirstOrDefault(filter =>
            string.Equals(filter.Key, key, StringComparison.Ordinal));

        if (selectedFilter is null)
        {
            return;
        }

        if (selectedFilter.IsSelected && CatalogFilters.Count(filter => filter.IsSelected) == 1)
        {
            return;
        }

        _selectedCategory = selectedFilter.Key;
        foreach (FilterChipTabItem filter in CatalogFilters)
        {
            filter.IsSelected = ReferenceEquals(filter, selectedFilter);
        }

        RefreshCatalogFilter();
    }

    private void RefreshCatalogFilter()
    {
        OnPropertyChanged(nameof(IsBrowsingCatalog));
        RebuildSections();
        NotifyPracticeAdProperties();
        if (IsSearchingCatalog && _selectedCategory == AllCategories)
        {
            LoadCustomSearchResultsAsync(CatalogQuery).FireAndForget();
        }
    }

    private async Task LoadCustomSearchResultsAsync(string query)
    {
        await Task.Delay(250);
        while (query == CatalogQuery && _selectedCategory == AllCategories && _hasMoreCustomTechniques)
        {
            int offset = _customTechniquesOffset;
            await LoadMoreCustomTechniquesAsync();
            if (offset == _customTechniquesOffset)
            {
                break;
            }
        }

        OnPropertyChanged(nameof(HasNoCatalogResults));
    }

    private void RebuildSections()
    {
        string query = CatalogQuery.Trim();
        string? todayNumber = TodayTechniqueItem?.Number;
        bool Matches(TechniqueItem item) => query.Length == 0
            || CultureInfo.CurrentCulture.CompareInfo.IndexOf(item.Title ?? string.Empty, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0
            || CultureInfo.CurrentCulture.CompareInfo.IndexOf(item.Subtitle ?? string.Empty, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        IReadOnlyList<TechniqueItem> sourceItems = _selectedCategory == AllCategories
            ? _mixedStaticItems
            : _staticItemsAll ?? [];
        TechniqueItem[] catalogItems = [.. sourceItems.Where(item =>
            (query.Length > 0 || string.IsNullOrEmpty(todayNumber) || item.Number != todayNumber)
            && (_selectedCategory == AllCategories || TechniqueFlavors.Parse(item.Flavor).ToString() == _selectedCategory)
            && Matches(item))];

        List<TechniqueGroup> groups = _selectedCategory == AllCategories
            ? catalogItems.Length == 0
                ? []
                : [new TechniqueGroup(string.Empty, catalogItems) { Key = "All", TotalCount = catalogItems.Length }]
            : [.. TechniqueSections.Build(catalogItems, _ => string.Empty)];
        if (_customGroup is not null && _selectedCategory == AllCategories)
        {
            if (!IsSearchingCatalog)
            {
                groups.Add(_customGroup);
            }
            else
            {
                TechniqueItem[] customMatches = [.. _customGroup.Where(Matches)];
                if (customMatches.Length > 0)
                {
                    groups.Add(new TechniqueGroup(_customGroup.Title, customMatches) { IsCustom = true });
                }
            }
        }

        TechniqueGroups.ReplaceAll(groups);
        OnPropertyChanged(nameof(HasNoCatalogResults));
    }

    private static string SectionTitle(TechniqueFlavor flavor) => flavor switch
    {
        TechniqueFlavor.Body => AppStrings.PracticeFilterBody,
        TechniqueFlavor.Mind => AppStrings.PracticeFilterMind,
        TechniqueFlavor.Heart => AppStrings.PracticeCatalogEmotions,
        TechniqueFlavor.Action => AppStrings.PracticeFilterAction,
        _ => string.Empty
    };
}
