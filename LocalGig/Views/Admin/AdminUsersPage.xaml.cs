using LocalGig.Models;

namespace LocalGig.Views.Admin;

public partial class AdminUsersPage : BasePage
{
    public AdminUsersPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnSearch(object? sender, TextChangedEventArgs e) => await LoadAsync();
    async void OnRole(object? sender, string r) => await LoadAsync();
    async Task LoadAsync() => List.ItemsSource = await Admin.GetUsersAsync(SearchEntry.Text, RoleChips.Selected);

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not UserItem u) return;
        var reports = await Admin.GetReportsForAsync(u.User.UserId);
        var body = $"{u.User.Email}\n{u.User.Phone} · Brgy. {u.User.Barangay}\nJoined {Fmt.Day(u.User.CreatedAt)}\n\n"
                 + (reports.Count == 0 ? "No reports." : $"Reports ({reports.Count}):\n" + string.Join("\n", reports.Select(r => $"• {r.Reason} ({Fmt.Day(r.At)})")));
        await DisplayAlertAsync(u.Name, body, "Close");
    }

    async void OnBlock(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not UserItem u) return;
        var block = !u.User.IsBlocked;
        var msg = block ? $"{u.Name} won't be able to sign in until unblocked." : $"{u.Name} will be able to sign in again.";
        if (!await DisplayAlertAsync(block ? "Block user?" : "Unblock user?", msg, block ? "Block" : "Unblock", "Cancel")) return;
        if (!await Ok(await Admin.SetBlockedAsync(u.User.UserId, block))) return;
        Toast(block ? $"{u.Name} blocked" : $"{u.Name} unblocked");
        await LoadAsync();
    });
}
