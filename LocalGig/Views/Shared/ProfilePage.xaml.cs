using LocalGig.Data;
using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig.Views.Shared;

public partial class ProfilePage : BasePage
{
    public ProfilePage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var me = Me;
        Av.Initials = me.Initials; Av.Photo = me.PhotoPath;
        Av.Fill = (Color)Application.Current!.Resources[me.Role switch { Roles.Worker => "WorkerBlue", Roles.Admin => "AdminPurple", _ => "PrimaryDark" }];
        NameLabel.Text = me.FullName; EmailLabel.Text = me.Email; RolePill.Text = me.Role;
        PhoneRow.Value = FormatPhone(me.Phone); BrgyRow.Value = string.IsNullOrWhiteSpace(me.Barangay) ? "" : $"Brgy. {me.Barangay}";
        SinceRow.Value = me.CreatedAt.ToString("MMMM d, yyyy");
        WorkerRow.IsVisible = WorkerDivider.IsVisible = me.Role == Roles.Worker;
        NotificationsRow.Badge = await Notes.UnreadCountAsync(me.UserId);
        MessagesRow.IsVisible = MessagesDivider.IsVisible = me.Role != Roles.Admin;
        MessagesRow.Badge = await Chat.UnreadCountAsync(me.UserId);
    }

    static string FormatPhone(string phone)
    {
        var d = new string(phone.Where(char.IsDigit).ToArray());
        return d.Length == 11 && d.StartsWith("09") ? $"{d[..4]} {d[4..7]} {d[7..]}" : phone;
    }

    async void OnEditProfile(object? sender, EventArgs e) => await Shell.Current.GoToAsync("editprofile");
    async void OnChangePassword(object? sender, EventArgs e) => await Shell.Current.GoToAsync("changepassword");
    async void OnWorkerProfile(object? sender, EventArgs e) => await Shell.Current.GoToAsync("workerprofile");
    async void OnMessages(object? sender, EventArgs e) => await Shell.Current.GoToAsync("messages");
    async void OnNotifications(object? sender, EventArgs e) => await Shell.Current.GoToAsync("notifications");
    async void OnHistory(object? sender, EventArgs e) => await Shell.Current.GoToAsync("history");

    async void OnLogout(object? sender, EventArgs e)
    {
        if (await DisplayAlertAsync("Log out?", "You can sign in again any time.", "Log Out", "Cancel")) await AppShell.LogoutAsync();
    }
}
