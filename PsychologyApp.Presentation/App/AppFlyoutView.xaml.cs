namespace PsychologyApp.Presentation.App;

public partial class AppFlyoutView : ContentView
{
    public AppFlyoutView() => InitializeComponent();

    internal void Update(AppMenuEntry profile, AppMenuEntry[] mine, AppMenuEntry[] read, AppMenuEntry[] support, AppMenuEntry[] app)
    {
        MenuProfileCard.BindingContext = profile;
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
}
