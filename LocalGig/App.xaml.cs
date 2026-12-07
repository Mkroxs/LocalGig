namespace LocalGig;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light; // the design system is light only
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell());
}
