using LocalGig.Models;

namespace LocalGig.Views.Client;

public partial class MyGigsPage : BasePage
{
    public MyGigsPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnFilter(object? sender, string status) => await LoadAsync();
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync() => List.ItemsSource = await Gigs.GetClientGigsAsync(Me.UserId, Filter.Selected);

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not GigItem g) return;
        if (g.Status == GigStatus.Open) { await Shell.Current.GoToAsync($"applicants?gigId={g.GigId}"); return; }
        var tx = (await Tx.GetForUserAsync(Me.UserId)).FirstOrDefault(t => t.Tx.GigId == g.GigId);
        if (tx is not null) await Shell.Current.GoToAsync($"transaction?id={tx.TransactionId}");
    }

    async void OnEdit(object? sender, EventArgs e)
    {
        if (((Button)sender!).CommandParameter is GigItem g) await Shell.Current.GoToAsync($"editgig?gigId={g.GigId}");
    }

    async void OnDelete(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not GigItem g) return;
        if (!await DisplayAlertAsync("Delete gig?", $"\"{g.Title}\" and its {g.ApplicantText} will be deleted.", "Delete", "Cancel")) return;
        if (await Ok(await Gigs.DeleteGigAsync(g.GigId, Me.UserId))) { Toast("Gig deleted"); await LoadAsync(); }
    });
}
