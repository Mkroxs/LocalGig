using LocalGig.Models;

namespace LocalGig.Views.Worker;

/// <summary>A worker's job card with the next step it allows.</summary>
public class JobRow(TxItem item)
{
    public TxItem Item { get; } = item;
    public string ClientText => "Client: " + Item.ClientName;
    public string ActionText => Item.Status switch
    {
        TxStatus.Pending => "Start Job",
        TxStatus.Ongoing => "Mark as Done",
        TxStatus.ForConfirmation when Item.Tx.CashConfirmedByClient => "Confirm Cash Received",
        _ => "",
    };
    public bool HasAction => ActionText != "";
    public string Hint => Item.Status switch
    {
        TxStatus.ForConfirmation when !Item.Tx.CashConfirmedByClient => "Waiting for the client to confirm and pay",
        TxStatus.Completed => "Paid · " + Item.Tx.PaymentMethod,
        TxStatus.Cancelled => "Cancelled",
        _ => Item.Tx.IsPaid ? "Client paid in advance" : "",
    };
}

public partial class MyJobsPage : BasePage
{
    public MyJobsPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnFilter(object? sender, string s) => await LoadAsync();
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync()
    {
        var all = (await Tx.GetForUserAsync(Me.UserId)).Where(t => t.Tx.WorkerId == Me.UserId);
        all = Filter.Selected switch
        {
            "Completed" => all.Where(t => t.Status == TxStatus.Completed),
            "Cancelled" => all.Where(t => t.Status == TxStatus.Cancelled),
            _ => all.Where(t => t.Status is not (TxStatus.Completed or TxStatus.Cancelled)),
        };
        List.ItemsSource = all.Select(t => new JobRow(t)).ToList();
    }

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is JobRow r) await Shell.Current.GoToAsync($"transaction?id={r.Item.TransactionId}");
    }

    async void OnAction(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not JobRow r) return;
        var id = r.Item.TransactionId;
        string? error;
        switch (r.Item.Status)
        {
            case TxStatus.Pending:
                error = await Tx.StartJobAsync(id, Me.UserId); if (error is null) Toast("Job started · status is now Ongoing"); break;
            case TxStatus.Ongoing:
                if (!await DisplayAlert("Mark as done?", "The client will be asked to confirm the work and pay.", "Mark as Done", "Cancel")) return;
                error = await Tx.MarkDoneAsync(id, Me.UserId); if (error is null) Toast("Sent to the client for confirmation"); break;
            default:
                if (!await DisplayAlert("Cash received?", $"Confirm you received {r.Item.AmountText} in cash. The 5% fee ({Fmt.Peso(r.Item.Tx.ServiceFee)}) is taken from your wallet.", "Confirm", "Cancel")) return;
                error = await Tx.ConfirmCashReceivedAsync(id, Me.UserId); if (error is null) Toast("Payment completed"); break;
        }
        if (await Ok(error)) await LoadAsync();
    });
}
