#if ANDROID || (IOS && !MACCATALYST)
using CommunityToolkit.Maui.Behaviors;
using CommunityToolkit.Maui.Core;
using Microsoft.Extensions.Logging;
#endif
using PsychologyApp.Presentation.Pages.RunTechniqueSession.Techniques;
using PsychologyApp.Presentation.Pages.RunTests.TestsList;

namespace PsychologyApp.Presentation.App;

public partial class AppShell
{
    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ApplyTabBarChrome();
        ApplyStatusBarChrome(e.RequestedTheme == AppTheme.Dark);
        // The menu tiles take their colours per theme.
        InvalidateMenu();
    }

    private void OnPreferencesChanged()
    {
        ApplyLocalization();
        RefreshShellTabPageTitles();
    }

    public void ApplyLocalization()
    {
        ApplyTabBarChrome();
        ApplyStatusBarChrome(IsDarkRequestedTheme());
        PracticeTab.Title = AppStrings.ShellTabPracticeShort;
        ChatTab.Title = AppStrings.ShellBottomChat;
        DetectorTab.Title = AppStrings.ShellTabDetectorShort;
        JournalTab.Title = AppStrings.ShellTabJournalShort;
        InvalidateMenu();
    }

    private void RefreshShellTabPageTitles()
    {
        for (int index = 0; index < _tabsMaterialized.Length; index++)
        {
            UpdateTabPageTitle(GetTabShellContent(index));
        }
    }

    private void UpdateTabPageTitle(ShellContent tab)
    {
        if (GetTabRootPage(tab) is not ContentPage page)
        {
            return;
        }

        string? title = page.BindingContext switch
        {
            TechniquesViewModel techniques => techniques.PageTitle,
            TestsListViewModel tests => tests.PageTitle,
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(title))
        {
            page.Title = title;
        }
    }

    private void ApplyTabBarChrome()
    {
        ResourceDictionary? resources = Microsoft.Maui.Controls.Application.Current?.Resources;
        Color unselected = ResolveColor(resources, "Gray400", Color.FromArgb("#919191"));
        Color tabBarBackground = ResolveColor(resources, "White", Colors.White);

        if (Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark)
        {
            tabBarBackground = ResolveColor(resources, "Gray950", Color.FromArgb("#141414"));
        }

        SetValue(Shell.TabBarBackgroundColorProperty, tabBarBackground);
        string accentTextKey = IsDarkRequestedTheme() ? "PrimaryTextDark" : "PrimaryTextLight";
        // A single active resource lets open navigation templates repaint when the requested theme changes.
        Color navigationBackIconColor = ResolveColor(resources, accentTextKey, Colors.DodgerBlue);
        if (resources is not null)
        {
            resources["NavigationBackIconColor"] = navigationBackIconColor;
        }

        SetDynamicResource(Shell.TabBarForegroundColorProperty, accentTextKey);
        SetDynamicResource(Shell.TabBarTitleColorProperty, accentTextKey);
        SetValue(Shell.TabBarUnselectedColorProperty, unselected);
    }

    private void ApplyStatusBarChrome(bool isDark)
    {
#if ANDROID || (IOS && !MACCATALYST)
#if IOS
        if (!OperatingSystem.IsIOSVersionAtLeast(15))
        {
            return;
        }
#endif
        if (Handler is null)
        {
            return;
        }

        try
        {
            ResourceDictionary? resources = Microsoft.Maui.Controls.Application.Current?.Resources;
            Color color = isDark
                ? ResolveColor(resources, "Gray950", Color.FromArgb("#141414"))
                : ResolveColor(resources, "White", Colors.White);
            StatusBarStyle style = isDark ? StatusBarStyle.LightContent : StatusBarStyle.DarkContent;
#if IOS
            // This branch is compiled only for iOS and the guard above enforces the toolkit's iOS 15 minimum.
            // The toolkit's Mac Catalyst exclusion still triggers CA1416 in the iOS build.
#pragma warning disable CA1416
#endif
            if (Behaviors.OfType<StatusBarBehavior>().FirstOrDefault() is { } statusBar)
            {
                statusBar.StatusBarColor = color;
                statusBar.StatusBarStyle = style;
            }
            else
            {
                Behaviors.Add(new StatusBarBehavior { StatusBarColor = color, StatusBarStyle = style });
            }
#if IOS
#pragma warning restore CA1416
#endif
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Status bar chrome update skipped.");
        }
#endif
    }

    private static bool IsDarkRequestedTheme() =>
        Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark;

    private static Color ResolveColor(ResourceDictionary? resources, string key, Color fallback) =>
        resources?.TryGetValue(key, out object? value) == true && value is Color color ? color : fallback;

    private void UpdateTabIcons()
    {
        ShellSection? current = (CurrentItem ?? Items.FirstOrDefault())?.CurrentItem;
        foreach ((ShellContent content, string icon) in _bottomTabs)
        {
            // A ShellContent placed straight in the tab bar sits in an implicit section.
            bool selected = ReferenceEquals(content.Parent, current);
            content.Icon = TabIcons.Get(icon, filled: selected);
        }
    }
}
