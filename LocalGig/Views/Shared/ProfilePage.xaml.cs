using LocalGig.Data;
using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig.Views.Shared;

public partial class ProfilePage : BasePage
{
    public ProfilePage() => InitializeComponent();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var me = Me;
        Av.Initials = me.Initials;
        Av.Fill = (Color)Application.Current!.Resources[me.Role == Roles.Worker ? "WorkerBlue" : "Primary"];
        NameLabel.Text = me.FullName; EmailLabel.Text = me.Email; RolePill.Text = me.Role;
        NameEntry.Text = me.FullName; PhoneEntry.Text = me.Phone; BrgyEntry.Text = me.Barangay;
        WorkerProfileButton.IsVisible = me.Role == Roles.Worker;
    }

    async void OnSaveProfile(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await Ok(await Auth.UpdateProfileAsync(NameEntry.Text ?? "", PhoneEntry.Text ?? "", BrgyEntry.Text ?? ""))) return;
        Toast("Profile updated");
        OnAppearing();
    });

    async void OnChangePassword(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await Ok(await Auth.ChangePasswordAsync(CurrentPw.Text ?? "", NewPw.Text ?? ""))) return;
        CurrentPw.Text = NewPw.Text = "";
        Toast("Password updated");
    });

    async void OnWorkerProfile(object? sender, EventArgs e) => await Shell.Current.GoToAsync("workerprofile");
    async void OnNotifications(object? sender, EventArgs e) => await Shell.Current.GoToAsync("notifications");
    async void OnHistory(object? sender, EventArgs e) => await Shell.Current.GoToAsync("history");

    async void OnLogout(object? sender, EventArgs e)
    {
        if (await DisplayAlert("Log out?", "You can sign in again any time.", "Log Out", "Cancel")) await AppShell.LogoutAsync();
    }

    async void OnReset(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await DisplayAlert("Reset demo data?", "This deletes the local database and loads the original demo accounts, gigs and transactions again.", "Reset", "Cancel")) return;
        await ServiceHelper.Get<AppDatabase>().ResetAsync();
        await AppShell.LogoutAsync();
    });
}
