using LocalGig.Models;

namespace LocalGig.Views.Auth;

public partial class RegisterPage : BasePage
{
    string _role = Roles.Client;

    public RegisterPage()
    {
        InitializeComponent();
        ShowRole();
    }

    void OnRole(object? sender, EventArgs e) { _role = (string)((Button)sender!).CommandParameter; ShowRole(); }

    void ShowRole()
    {
        var primary = (Color)Application.Current!.Resources["Primary"];
        foreach (var (b, on) in new[] { (ClientRole, _role == Roles.Client), (WorkerRole, _role == Roles.Worker) })
        {
            b.BackgroundColor = on ? primary : Colors.Transparent;
            b.TextColor = on ? Colors.White : (Color)Application.Current.Resources["TextSecondary"];
        }
        RoleHint.Text = _role == Roles.Client ? "Clients post gigs, hire workers, and pay." : "Workers find gigs nearby, apply, and earn.";
    }

    async void OnCreate(object? sender, EventArgs e) => await Busy(async () =>
    {
        ErrorLabel.IsVisible = false;
        var (user, error) = await Auth.RegisterAsync(NameEntry.Text ?? "", EmailEntry.Text ?? "", PhoneEntry.Text ?? "", BrgyEntry.Text ?? "", PasswordEntry.Text ?? "", _role);
        if (user is null) { ErrorLabel.Text = error; ErrorLabel.IsVisible = true; return; }
        HideKeyboard();
        Toast($"Account created. Welcome, {user.FullName.Split(' ')[0]}!");
        await AppShell.GoHomeAsync(user);
        if (user.Role == Roles.Worker) await Shell.Current.GoToAsync("workerprofile");
    });
}
