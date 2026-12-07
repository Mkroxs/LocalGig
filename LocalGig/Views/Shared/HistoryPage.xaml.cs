using LocalGig.Models;

namespace LocalGig.Views.Shared;

/// <summary>The signed-in user's transactions, filtered by status and (optionally) a date range.</summary>
public partial class HistoryPage : BasePage
{
    bool _ready;
    public HistoryPage()
    {
        InitializeComponent();
        FromDate.Date = DateTime.Today.AddDays(-30); ToDate.Date = DateTime.Today;
        FromDate.IsEnabled = ToDate.IsEnabled = false;
        _ready = true;
    }

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnFilter(object? sender, string s) => await LoadAsync();
    async void OnDate(object? sender, DateChangedEventArgs e) { if (_ready) await LoadAsync(); }
    async void OnDatesToggled(object? sender, CheckedChangedEventArgs e)
    {
        FromDate.IsEnabled = ToDate.IsEnabled = e.Value;
        await LoadAsync();
    }

    async Task LoadAsync()
    {
        DateTime? from = UseDates.IsChecked ? FromDate.Date : null, to = UseDates.IsChecked ? ToDate.Date : null;
        var list = await Tx.GetForUserAsync(Me.UserId, Filter.Selected, from, to);
        List.ItemsSource = list;
        SummaryLabel.Text = $"{list.Count} transaction(s) · total {Fmt.Peso(list.Where(t => t.Status == TxStatus.Completed).Sum(t => t.Tx.Amount))} completed";
    }

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is TxItem t) await Shell.Current.GoToAsync($"transaction?id={t.TransactionId}");
    }
}
