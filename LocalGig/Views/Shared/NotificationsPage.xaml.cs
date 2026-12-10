using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class NotificationsPage : BasePage
{
    public record Row(Notification N)
    {
        public bool Unread => !N.IsRead;
        public bool HasLink => !string.IsNullOrEmpty(N.Link);
        public string When => Fmt.Ago(N.At);
        public Color Bg => N.IsRead ? Colors.White : Color.FromArgb("#F2FAF7");
        public Color Outline => Color.FromArgb(N.IsRead ? "#ECEFEE" : "#CBE8DF");

        string Kind => N.Title switch
        {
            var t when t.Contains("cancel", StringComparison.OrdinalIgnoreCase) || t.Contains("not selected", StringComparison.OrdinalIgnoreCase)
                    || t.Contains("removed", StringComparison.OrdinalIgnoreCase) || t.Contains("dispute", StringComparison.OrdinalIgnoreCase) => "alert",
            var t when t.Contains("payment", StringComparison.OrdinalIgnoreCase) || t.Contains("cash", StringComparison.OrdinalIgnoreCase)
                    || t.Contains("completed", StringComparison.OrdinalIgnoreCase) => "wallet",
            var t when t.Contains("review", StringComparison.OrdinalIgnoreCase) => "star",
            var t when t.Contains("hired", StringComparison.OrdinalIgnoreCase) || t.Contains("applicant", StringComparison.OrdinalIgnoreCase)
                    || t.Contains("job", StringComparison.OrdinalIgnoreCase) || t.Contains("gig", StringComparison.OrdinalIgnoreCase)
                    || t.Contains("work", StringComparison.OrdinalIgnoreCase) => "work",
            _ => "bell",
        };

        public string Icon => $"ic_n_{Kind}.png";
        public Color TileBg => Color.FromArgb(Kind switch
        {
            "alert" => "#FEE2E2", "wallet" => "#DCFCE7", "star" => "#FEF3C7", "work" => "#DBEAFE", _ => "#E3F4EF",
        });
    }

    public NotificationsPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var rows = (await Notes.GetAsync(Me.UserId)).Select(n => new Row(n)).ToList();
        var unread = rows.Count(r => r.Unread);
        SummaryLabel.Text = rows.Count == 0 ? "" : unread > 0 ? $"{unread} new · {rows.Count} total" : $"{rows.Count} notifications";
        SummaryLabel.IsVisible = rows.Count > 0;
        List.ItemsSource = rows;
        await Notes.MarkAllReadAsync(Me.UserId);
    }

    async void OnTap(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not Row { HasLink: true } r) return;
        try { await Shell.Current.GoToAsync(r.N.Link!); }
        catch { await Ok("This item is no longer available.", "Not found"); }
    }
}
