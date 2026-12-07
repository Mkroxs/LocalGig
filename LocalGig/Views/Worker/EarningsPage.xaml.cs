using LocalGig.Models;

namespace LocalGig.Views.Worker;

public partial class EarningsPage : BasePage
{
    public EarningsPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync()
    {
        var id = Me.UserId;
        EarnedLabel.Text = Fmt.Peso(await Wallet.TotalEarnedAsync(id));
        var bal = await Wallet.GetBalanceAsync(id);
        BalanceLabel.Text = Fmt.Peso(bal);
        BalanceLabel.TextColor = bal < 0 ? (Color)Application.Current!.Resources["Danger"] : (Color)Application.Current!.Resources["TextPrimary"];
        NegativeHint.IsVisible = bal < 0;

        var done = (await Tx.GetForUserAsync(id, TxStatus.Completed)).Where(t => t.Tx.WorkerId == id).ToList();
        JobsLabel.Text = done.Count.ToString();
        var rating = await Gigs.GetRatingAsync(id);
        RatingLabel.Text = rating > 0 ? $"★ {rating:0.0}" : "—";
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        MonthLabel.Text = Fmt.Peso(done.Where(t => t.Tx.CompletedAt >= start).Sum(t => t.Tx.WorkerNet));

        BindableLayout.SetItemsSource(LedgerList, (await Wallet.GetLedgerAsync(id)).Take(8).ToList());
        BindableLayout.SetItemsSource(ReviewList, await Gigs.GetReviewsAsync(id));
        UnreadDot.IsVisible = await Notes.UnreadCountAsync(id) > 0;
    }

    async void OnCashIn(object? sender, EventArgs e) => await Busy(async () =>
    {
        var text = await DisplayPromptAsync("Cash in (GCash · simulated)", "Amount to add (₱100 – ₱50,000)", "Cash In", "Cancel", "e.g. 500", keyboard: Keyboard.Numeric);
        if (text is null) return;
        if (!await Ok(await Wallet.CashInAsync(Me.UserId, ParseMoney(text) ?? 0))) return;
        Toast("Cash in successful");
        await LoadAsync();
    });

    async void OnHistory(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("history");
    async void OnBell(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("notifications");
}
