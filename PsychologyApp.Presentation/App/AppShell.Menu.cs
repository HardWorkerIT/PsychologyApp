using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Navigation;

namespace PsychologyApp.Presentation.App;

public partial class AppShell
{
    /// <summary>
    /// Fills the burger menu. Its pages open over the current tab, so the tabs stay where they were and Back returns to them; whatever
    /// was open over the tab is closed first, so the menu never stacks one section on another.
    /// </summary>
    private void BuildMenu()
    {
        bool dark = IsDarkRequestedTheme();
        AppMenuEntry profile = MenuEntry("Person", AppStrings.ProfileTitle, AppMenuTone.Mine, navigation => navigation.GoToUserProfileAsync(), dark);
        AppMenuEntry[] mine =
        [
            MenuEntry("Insights", AppStrings.InsightsTitle, AppMenuTone.Mine, navigation => navigation.GoToInsightsAsync(), dark),
            MenuEntry("AccessibilityNew", AppStrings.BodyTitle, AppMenuTone.Mine, navigation => navigation.GoToBodyAsync(), dark)
        ];
        AppMenuEntry[] read =
        [
            MenuEntry("AutoAwesome", AppStrings.ArticlesForYou, AppMenuTone.Read, navigation => navigation.GoToForYouAsync(), dark),
            MenuEntry("School", AppStrings.ArticlesCourses, AppMenuTone.Read, navigation => navigation.GoToCoursesAsync(), dark),
            MenuEntry("Article", AppStrings.ShellTabArticlesShort, AppMenuTone.Read, navigation => navigation.GoToArticlesAsync(), dark)
        ];
        AppMenuEntry[] support =
        [
            MenuEntry("Anchor", AppStrings.AnchorThoughtsTitle, AppMenuTone.Support, navigation => navigation.GoToAnchorThoughtsAsync(), dark),
            MenuEntry("FormatQuote", AppStrings.ShellTabMotivatorShort, AppMenuTone.Support, navigation => navigation.GoToQuotesAsync(), dark),
            MenuEntry("Headphones", AppStrings.ShellTabMusicShort, AppMenuTone.Support, navigation => navigation.GoToPrayersAsync(), dark)
        ];
        AppMenuEntry[] app =
        [
            MenuEntry("HealthAndSafety", AppStrings.CrisisHubTitle, AppMenuTone.Help, navigation => navigation.GoToCrisisHubAsync(), dark),
            MenuEntry("Settings", AppStrings.OptionsTitle, AppMenuTone.App, navigation => navigation.GoToOptionsAsync(), dark)
        ];

        MenuProfileCard.BindingContext = profile;
        // No streak here: a count that falls to zero after a hard day reads as a reproach in an app like this one.
        MenuFooterPrivacy.Text = AppStrings.MenuFooterPrivacy;
        MenuFooterVersion.Text = AppStrings.InfoAppVersion(AppInfo.Current.VersionString);
        MenuMineTitle.Text = AppStrings.MenuGroupMine;
        MenuReadTitle.Text = AppStrings.MenuGroupRead;
        MenuSupportTitle.Text = AppStrings.MenuGroupSupport;
        BindableLayout.SetItemsSource(MenuMine, mine);
        BindableLayout.SetItemsSource(MenuRead, read);
        BindableLayout.SetItemsSource(MenuSupport, support);
        BindableLayout.SetItemsSource(MenuApp, app);
    }

    /// <summary>Back with the menu open closes the menu, as on any Android app; Shell left it to the system, which closed the app.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (FlyoutIsPresented)
        {
            FlyoutIsPresented = false;
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private AppMenuEntry MenuEntry(
        string icon, string title, AppMenuTone tone, Func<INavigationService, Task> open, bool dark) =>
        new(icon, title, new AsyncCommand(async () =>
        {
            FlyoutIsPresented = false;
            INavigationService navigation = _navigationServiceFactory();
            await navigation.GoToRootAsync();
            await open(navigation);
        }), tone, dark);
}
