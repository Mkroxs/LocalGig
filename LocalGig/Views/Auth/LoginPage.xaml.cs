namespace LocalGig.Views.Auth;

public partial class LoginPage : BasePage
{
    public LoginPage() => InitializeComponent();

    async void OnSignIn(object? sender, EventArgs e) => await Busy(async () =>
    {
        ErrorLabel.IsVisible = false;
        var (user, error) = await Auth.LoginAsync(EmailEntry.Text ?? "", PasswordEntry.Text ?? "");
        if (user is null) { ErrorLabel.Text = error; ErrorLabel.IsVisible = true; return; }
        HideKeyboard();
        PasswordEntry.Text = "";
        await AppShell.GoHomeAsync(user);
    });

    async void OnRegister(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("register");
}
