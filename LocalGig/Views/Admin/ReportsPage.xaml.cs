using LocalGig.Models;

namespace LocalGig.Views.Admin;

public partial class ReportsPage : BasePage
{
    bool _ready;
    public ReportsPage()
    {
        InitializeComponent();
        FromDate.Date = DateTime.Today.AddDays(-27); ToDate.Date = DateTime.Today;
        _ready = true;
    }

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnDate(object? sender, DateChangedEventArgs e) { if (_ready) await LoadAsync(); }

    async Task LoadAsync()
    {
        if (ToDate.Date < FromDate.Date) { await Ok("The end date must be after the start date."); return; }
        var (revenue, count, volume, weeks, categories, top) = await Admin.GetReportAsync(FromDate.Date ?? DateTime.Today, ToDate.Date ?? DateTime.Today);
        RevenueLabel.Text = Fmt.Peso(revenue);
        RevenueSub.Text = $"{count} completed transactions · {Fmt.Peso(volume)} total volume";
        BindableLayout.SetItemsSource(WeekBars, weeks);
        BindableLayout.SetItemsSource(CatBars, categories);
        BindableLayout.SetItemsSource(TopList, top);
    }
}
