#if ANDROID
namespace PsychologyApp.Presentation.Platforms.Android;

/// <summary>Owns the two realized ad rows in a virtualized catalog.</summary>
internal sealed class VkCatalogAdRows(
    object source,
    string bannerEligibility,
    string nativeEligibility,
    Thickness bannerMargin,
    Thickness nativeMargin = default)
{
    private ContentView? _bannerRow;
    private ContentView? _nativeRow;
    private bool _isPageVisible;

    public void SetPageVisible(bool visible)
    {
        if (_isPageVisible == visible)
        {
            return;
        }

        _isPageVisible = visible;
        if (visible)
        {
            Mount(_bannerRow, isBanner: true);
            Mount(_nativeRow, isBanner: false);
        }
        else
        {
            Unmount(_bannerRow);
            Unmount(_nativeRow);
        }
    }

    public void BindRow(ContentView row, bool? isBanner)
    {
        if (isBanner != true && ReferenceEquals(_bannerRow, row))
        {
            Unmount(row);
            _bannerRow = null;
        }

        if (isBanner != false && ReferenceEquals(_nativeRow, row))
        {
            Unmount(row);
            _nativeRow = null;
        }

        if (isBanner is not bool banner)
        {
            return;
        }

        ref ContentView? slot = ref (banner ? ref _bannerRow : ref _nativeRow);
        if (!ReferenceEquals(slot, row))
        {
            Unmount(slot);
            slot = row;
        }

        Mount(row, banner);
    }

    private void Mount(ContentView? row, bool isBanner)
    {
        if (!_isPageVisible || row is null || row.Content is not null)
        {
            return;
        }

        if (isBanner)
        {
            VkBannerView banner = new() { Margin = bannerMargin };
            banner.SetBinding(VkBannerView.IsEligibleProperty, new Binding(bannerEligibility) { Source = source });
            banner.AdLoadedChanged += (_, _) => SetRowVisible(row, banner.IsAdLoaded);
            row.Content = banner;
            SetRowVisible(row, banner.IsAdLoaded);
        }
        else
        {
            VkNativeView native = new() { Margin = nativeMargin };
            native.SetBinding(VkNativeView.IsEligibleProperty, new Binding(nativeEligibility) { Source = source });
            native.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(VkNativeView.IsAdLoaded))
                {
                    SetRowVisible(row, native.IsAdLoaded);
                }
            };
            row.Content = native;
            SetRowVisible(row, native.IsAdLoaded);
        }
    }

    private static void SetRowVisible(ContentView row, bool isVisible)
    {
        // Group footers can keep their measured size when only IsVisible changes on Android.
        row.HeightRequest = isVisible ? -1 : 0;
        row.Margin = Thickness.Zero;
        row.IsVisible = isVisible;
    }

    private static void Unmount(ContentView? row)
    {
        if (row is not null)
        {
            row.Content?.Handler?.DisconnectHandler();
            row.Content = null;
            row.HeightRequest = 0;
            row.Margin = Thickness.Zero;
            row.IsVisible = false;
        }
    }
}
#endif
