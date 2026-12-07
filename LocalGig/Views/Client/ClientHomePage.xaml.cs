using LocalGig.Models;

namespace LocalGig.Views.Client;

public partial class ClientHomePage : BasePage
{
    public ClientHomePage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync()
    {
        var me = Me;
        var h = DateTime.Now.Hour;
        GreetingLabel.Text = h < 12 ? "Good morning," : h < 18 ? "Good afternoon," : "Good evening,";
        NameLabel.Text = me.FullName;
        BrgyLabel.Text = "📍 Brgy. " + me.Barangay;
        BalanceLabel.Text = Fmt.Peso(await Wallet.GetBalanceAsync(me.UserId));
        var ledger = await Wallet.GetLedgerAsync(me.UserId);
        var lastTop = ledger.FirstOrDefault(l => l.Entry.Type == "CashIn");
        WalletSub.Text = lastTop is null ? "Cash in to pay workers from your wallet" : "Last top-up " + Fmt.Day(lastTop.Entry.At);
        UnreadDot.IsVisible = await Notes.UnreadCountAsync(me.UserId) > 0;

        var gigs = await Gigs.GetClientGigsAsync(me.UserId, null);
        BindableLayout.SetItemsSource(GigList, gigs.Where(g => g.Status is GigStatus.Open or GigStatus.Hired or GigStatus.Ongoing).Take(4).ToList());
        BindableLayout.SetItemsSource(ActivityList, ledger.Take(5).ToList());
    }

    async void OnGigTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not GigItem g) return;
        if (g.Status == GigStatus.Open) { await Shell.Current.GoToAsync($"applicants?gigId={g.GigId}"); return; }
        var tx = (await Tx.GetForUserAsync(Me.UserId)).FirstOrDefault(t => t.Tx.GigId == g.GigId);
        if (tx is not null) await Shell.Current.GoToAsync($"transaction?id={tx.TransactionId}");
    }

    async void OnBell(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("notifications");
    async void OnCashIn(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//client/wallet");
    async void OnSeeAll(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//client/mygigs");
    async void OnPost(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//client/post");
}
