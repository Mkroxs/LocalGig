using LocalGig.Models;

namespace LocalGig.Views.Admin;

public partial class AdminTransactionsPage : BasePage
{
    bool _ready;
    public AdminTransactionsPage()
    {
        InitializeComponent();
        FromDate.Date = DateTime.Today.AddDays(-30); ToDate.Date = DateTime.Today;
        FromDate.IsEnabled = ToDate.IsEnabled = false;
        _ready = true;
    }

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnSearch(object? sender, TextChangedEventArgs e) => await LoadAsync();
    async void OnFilter(object? sender, string s) => await LoadAsync();
    async void OnDate(object? sender, DateChangedEventArgs e) { if (_ready) await LoadAsync(); }
    async void OnDatesToggled(object? sender, CheckedChangedEventArgs e) { FromDate.IsEnabled = ToDate.IsEnabled = e.Value; await LoadAsync(); }

    async Task LoadAsync()
    {
        DateTime? from = UseDates.IsChecked ? FromDate.Date : null, to = UseDates.IsChecked ? ToDate.Date : null;
        var list = await Tx.GetAllAsync(Filter.Selected, from, to, SearchEntry.Text);
        List.ItemsSource = list;
        SummaryLabel.Text = $"{list.Count} transaction(s) · volume {Fmt.Peso(list.Sum(t => t.Tx.Amount))} · fees {Fmt.Peso(list.Where(t => t.Status == TxStatus.Completed).Sum(t => t.Tx.ServiceFee))}";
    }

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is TxItem t) await Shell.Current.GoToAsync($"transaction?id={t.TransactionId}");
    }
}
