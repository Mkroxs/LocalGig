using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class PayPage : BasePage, IQueryAttributable
{
    int _id;
    TxItem? _t;
    decimal _balance;
    string _method = PayMethod.Wallet;

    public PayPage() => InitializeComponent();
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _id = int.Parse(query["id"].ToString()!);

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    async Task LoadAsync()
    {
        _t = await Tx.GetAsync(_id);
        if (_t is null) return;
        _balance = await Wallet.GetBalanceAsync(Me.UserId);
        RefLabel.Text = _t.ReferenceNo; GigLabel.Text = _t.GigTitle; WorkerLabel.Text = "Worker: " + _t.WorkerName;
        AmountLabel.Text = _t.AmountText; FeeLabel.Text = _t.FeeText; NetLabel.Text = _t.NetText;
        TotalLabel.Text = _t.Tx.IsPaid ? "₱0.00 (paid in advance)" : _t.AmountText;
        BalanceLabel.Text = "Balance " + Fmt.Peso(_balance);
        CashOption.IsVisible = !_t.Tx.IsPaid;
        if (_t.Tx.IsPaid) _method = PayMethod.Wallet;
        ShowMethod();
    }

    void ShowMethod()
    {
        var primary = (Color)Application.Current!.Resources["Primary"];
        var line = (Color)Application.Current.Resources["Line"];
        foreach (var (dot, card, on) in new[] { (WalletDot, WalletOption, _method == PayMethod.Wallet), (CashDot, CashOption, _method == PayMethod.Cash) })
        {
            dot.Stroke = on ? primary : Color.FromArgb("#B8C0BD");
            dot.BackgroundColor = on ? primary : Colors.White;
            card.Stroke = on ? primary : line;
        }
        var shortBy = _t is null || _t.Tx.IsPaid ? 0 : _t.Tx.Amount - _balance;
        ShortBanner.IsVisible = _method == PayMethod.Wallet && shortBy > 0;
        ShortLabel.Text = $"Insufficient wallet balance. You need {_t?.AmountText} but have {Fmt.Peso(_balance)}. Cash in {Fmt.Peso(shortBy)} or pay with cash.";
        PayButton.Text = _method == PayMethod.Cash ? "I Paid in Cash" : (_t?.Tx.IsPaid == true ? "Release Payment" : "Pay Now");
    }

    void OnWallet(object? sender, TappedEventArgs e) { _method = PayMethod.Wallet; ShowMethod(); }
    void OnCash(object? sender, TappedEventArgs e) { _method = PayMethod.Cash; ShowMethod(); }
    async void OnCashIn(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//client/wallet");

    async void OnPay(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (_t is null) return;
        var question = _method == PayMethod.Cash
            ? $"Confirm you handed {_t.AmountText} in cash to {_t.WorkerName}? The job completes when they confirm receiving it."
            : $"Pay {_t.AmountText} to {_t.WorkerName} from your wallet?";
        if (!await DisplayAlertAsync("Confirm payment", question, "Confirm", "Cancel")) return;

        var error = await Tx.ConfirmAndPayAsync(_id, Me.UserId, _method);
        if (!await Ok(error, "Payment failed")) { await LoadAsync(); return; }
        if (_method == PayMethod.Cash)
        {
            Toast("Waiting for the worker to confirm the cash");
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            Toast("Payment successful");
            await Shell.Current.GoToAsync($"../receipt?id={_id}");
        }
    });
}
