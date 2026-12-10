using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class WalletPage : BasePage
{
    public WalletPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync()
    {
        BalanceLabel.Text = Fmt.Peso(await Wallet.GetBalanceAsync(Me.UserId));
        BindableLayout.SetItemsSource(LedgerList, await Wallet.GetLedgerAsync(Me.UserId));
    }

    void OnQuick(object? sender, EventArgs e) => AmountEntry.Text = (string)((Button)sender!).CommandParameter;

    async void OnCashIn(object? sender, EventArgs e) => await Busy(async () =>
    {
        var amount = ParseMoney(AmountEntry.Text) ?? 0;
        if (amount > 0 && !await DisplayAlertAsync("Cash in via GCash", $"Add {Fmt.Peso(amount)} to your Local Gig wallet?", "Confirm", "Cancel")) return;
        if (!await Ok(await Wallet.CashInAsync(Me.UserId, amount))) return;
        AmountEntry.Text = "";
        Toast($"Cash in successful · {Fmt.Peso(amount)} added");
        await LoadAsync();
    });

    async void OnHistory(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("history");
}
