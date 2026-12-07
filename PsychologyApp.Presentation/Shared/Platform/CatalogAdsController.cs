#if ANDROID
using PsychologyApp.Presentation.Platforms.Android;
#endif

namespace PsychologyApp.Presentation.Shared.Platform;

/// <summary>
/// Owns the banner and native ad rows of a virtualized catalog and hides the platform split from the page,
/// so the catalog pages carry no ad <c>#if</c> blocks. On non-Android platforms every call is a no-op.
/// </summary>
internal sealed class CatalogAdsController
{
#if ANDROID
    private readonly VkCatalogAdRows _rows;

    private CatalogAdsController(VkCatalogAdRows rows) => _rows = rows;

    public static CatalogAdsController Create(
        object source,
        string bannerEligibility,
        string nativeEligibility,
        Thickness bannerMargin,
        Thickness nativeMargin = default) =>
        new(new VkCatalogAdRows(source, bannerEligibility, nativeEligibility, bannerMargin, nativeMargin));

    public void SetPageVisible(bool visible) => _rows.SetPageVisible(visible);

    public void BindRow(ContentView row, bool? isBanner) => _rows.BindRow(row, isBanner);
#else
    private CatalogAdsController()
    {
    }

    public static CatalogAdsController Create(
        object source,
        string bannerEligibility,
        string nativeEligibility,
        Thickness bannerMargin,
        Thickness nativeMargin = default) =>
        new();

    public void SetPageVisible(bool visible)
    {
    }

    public void BindRow(ContentView row, bool? isBanner)
    {
    }
#endif
}
