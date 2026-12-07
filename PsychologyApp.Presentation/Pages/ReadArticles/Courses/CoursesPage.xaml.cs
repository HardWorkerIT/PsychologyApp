using PsychologyApp.Presentation.Features.ReadArticles;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Platform;

namespace PsychologyApp.Presentation.Pages.ReadArticles.Courses;

public partial class CoursesPage : ContentPage
{
    private readonly CoursesViewModel _viewModel;
    private readonly CatalogAdsController _catalogAds;

    public CoursesPage(ICoursesViewModelFactory viewModelFactory)
    {
        InitializeComponent();
        _viewModel = viewModelFactory.Create(this);
        _catalogAds = CatalogAdsController.Create(_viewModel, nameof(CoursesViewModel.IsCourseBannerEligible),
            nameof(CoursesViewModel.IsCourseAdEligible), new Thickness(0, 16, 0, 16));
        BindingContext = _viewModel;
    }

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

    private void OnCourseAdFooterBindingContextChanged(object? sender, EventArgs e)
    {
        if (sender is ContentView row)
        {
            bool? isBanner = row.BindingContext switch
            {
                CourseSectionItem { HasBannerPlacement: true } => true,
                CourseSectionItem { HasAdPlacement: true } => false,
                _ => null
            };
            _catalogAds.BindRow(row, isBanner);
        }
    }
}
