namespace LocalGig.Views.Auth;

public partial class LoginPage : BasePage
{
    public LoginPage() => InitializeComponent();

    async void OnSignIn(object? sender, EventArgs e) => await Busy(async () =>
    {
        ErrorLabel.IsVisible = false;
        var (user, error) = await Auth.LoginAsync(EmailEntry.Text ?? "", PasswordEntry.Text ?? "");
        if (user is null) { ErrorLabel.Text = error; ErrorLabel.IsVisible = true; return; }
        PasswordEntry.Text = "";
        await AppShell.GoHomeAsync(user);
    });

    async void OnRegister(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("register");

    void OnDemo(object? sender, EventArgs e)
    {
        var parts = ((string)((Button)sender!).CommandParameter).Split('|');
        EmailEntry.Text = parts[0]; PasswordEntry.Text = parts[1];
    }
}
