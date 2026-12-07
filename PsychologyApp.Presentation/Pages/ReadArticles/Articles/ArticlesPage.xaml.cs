using PsychologyApp.Presentation.Features.ReadArticles;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Platform;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Articles;

public partial class ArticlesPage : ContentPage
{
    private readonly ArticlesViewModel _viewModel;
    private readonly CatalogAdsController _catalogAds;

    internal bool IsBrowsingGeneralCatalog => _viewModel.IsBrowsingGeneralCatalog;

    public ArticlesPage(IArticlesViewModelFactory viewModelFactory)
    {
        InitializeComponent();
        _viewModel = viewModelFactory.Create(this);
        _catalogAds = CatalogAdsController.Create(_viewModel, nameof(ArticlesViewModel.IsArticleBannerEligible),
            nameof(ArticlesViewModel.IsArticleAdEligible),
            new Thickness(0, 16, 0, 16), new Thickness(0, 16, 0, 16));
        BindingContext = _viewModel;
    }

    // "For you", the read marks and the course progress follow what happened since the tab was last seen.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _catalogAds.SetPageVisible(true);
        _viewModel.RefreshAdEligibility();
        _viewModel.RefreshAsync().FireAndForget();
    }

    protected override void OnDisappearing()
    {
        _catalogAds.SetPageVisible(false);
        base.OnDisappearing();
    }

    private void OnArticleAdFooterBindingContextChanged(object? sender, EventArgs e)
    {
        if (sender is ContentView row)
        {
            bool? isBanner = row.BindingContext switch
            {
                ArticleSectionItem { HasBannerPlacement: true } => true,
                ArticleSectionItem { HasAdPlacement: true } => false,
                _ => null
            };
            _catalogAds.BindRow(row, isBanner);
        }
    }
}
