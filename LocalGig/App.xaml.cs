namespace LocalGig;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
        Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.Application.SetWindowSoftInputModeAdjust(this, Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.WindowSoftInputModeAdjust.Resize);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Models.User? user = null;
        try { user = Task.Run(() => Services.ServiceHelper.Auth.RestoreSessionAsync()).GetAwaiter().GetResult(); }
        catch { Services.ServiceHelper.Auth.Logout(); }
        return new(new AppShell(user));
    }
}
