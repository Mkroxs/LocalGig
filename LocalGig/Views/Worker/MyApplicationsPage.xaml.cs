using LocalGig.Models;

namespace LocalGig.Views.Worker;

public partial class MyApplicationsPage : BasePage
{
    public MyApplicationsPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnFilter(object? sender, string s) => await LoadAsync();
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }
    async Task LoadAsync() => List.ItemsSource = await Gigs.GetWorkerApplicationsAsync(Me.UserId, Filter.Selected);

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ApplicationItem a) return;
        if (a.Status == AppStatus.Accepted)
        {
            var tx = (await Tx.GetForUserAsync(Me.UserId)).FirstOrDefault(t => t.Tx.GigId == a.App.GigId && t.Tx.WorkerId == Me.UserId);
            if (tx is not null) { await Shell.Current.GoToAsync($"transaction?id={tx.TransactionId}"); return; }
        }
        await Shell.Current.GoToAsync($"gigdetails?gigId={a.App.GigId}");
    }
}
