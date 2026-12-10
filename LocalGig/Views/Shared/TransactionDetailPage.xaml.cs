using LocalGig.Models;
using Microsoft.Maui.Controls.Shapes;

namespace LocalGig.Views.Shared;

public partial class TransactionDetailPage : BasePage, IQueryAttributable
{
    int _id;
    TxItem? _t;
    public TransactionDetailPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _id = int.Parse(query["id"].ToString()!);

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    static string Initials(string name) => string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0]));

    async Task LoadAsync()
    {
        _t = await Tx.GetAsync(_id);
        if (_t is null) return;
        var t = _t; var x = t.Tx;
        RefLabel.Text = t.ReferenceNo; Pill.Text = t.Status;
        GigLabel.Text = t.GigTitle; ScheduleLabel.Text = t.ScheduleText; CreatedLabel.Text = t.CreatedText;
        ClientName.Text = t.ClientName; ClientAv.Initials = Initials(t.ClientName); ClientAv.Photo = t.ClientPhoto;
        WorkerName.Text = t.WorkerName; WorkerAv.Initials = Initials(t.WorkerName); WorkerAv.Photo = t.WorkerPhoto;
        AmountLabel.Text = t.AmountText; FeeLabel.Text = t.FeeText; NetLabel.Text = t.NetText; MethodLabel.Text = t.MethodText;
        RefundRow.IsVisible = x.RefundedAmount > 0; RefundLabel.Text = Fmt.Peso(x.RefundedAmount);
        DisputeBanner.IsVisible = t.IsDisputed; DisputeLabel.Text = x.DisputeNote;

        DrawSteps(x.Status);
        BuildInfo(t);
        BuildActions(t);
        BindableLayout.SetItemsSource(Timeline, await Tx.GetLogsAsync(_id));
        _ = ShowLocationAsync(x);
    }

    // job location
    Gig? _gig;
    Location? _here;
    bool _askedLocation;

    async Task ShowLocationAsync(GigTransaction x)
    {
        try { _gig = await Gigs.GetGigAsync(x.GigId); } catch { return; }
        var show = _gig is not null && _gig.Location != "Online" && x.Status is not (TxStatus.Completed or TxStatus.Cancelled);
        LocationCard.IsVisible = show;
        if (!show) return;
        AddressLabel.Text = $"{_gig!.Location}, General Santos City";
        DistanceLabel.IsVisible = false;
        if (_gig.Latitude == 0) return;

        if (!_askedLocation)
        {
            _askedLocation = true;
            try
            {
                if (await Permissions.RequestAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted)
                    _here = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(8))) ?? await Geolocation.Default.GetLastKnownLocationAsync();
            }
            catch { _here = null; }
        }
        var km = _here is null ? -1 : Places.DistanceKm(_here.Latitude, _here.Longitude, _gig.Latitude, _gig.Longitude);
        DistanceLabel.IsVisible = km is >= 0 and < 60;
        DistanceLabel.Text = $"{km:0.0} km from you · about {Math.Max(2, (int)Math.Round(km * 1.3 / 25 * 60))} min by motorcycle";
    }

    Task OpenMapsAsync(bool directions)
    {
        var opts = new MapLaunchOptions { Name = _gig!.Title, NavigationMode = directions ? NavigationMode.Driving : NavigationMode.None };
        return _gig.Latitude != 0
            ? Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(_gig.Latitude, _gig.Longitude, opts)
            : Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(new Placemark { Thoroughfare = _gig.Location, Locality = "General Santos City", AdminArea = "South Cotabato", CountryName = "Philippines" }, opts);
    }

    async void OnViewMap(object? sender, EventArgs e)
    {
        if (_gig is null) return;
        try { await OpenMapsAsync(false); } catch { await Ok("Install Google Maps to view the location."); }
    }

    async void OnDirections(object? sender, EventArgs e)
    {
        if (_gig is null) return;
        try { await OpenMapsAsync(true); } catch { await Ok("Install Google Maps to get turn-by-turn directions."); }
    }

    // status steps
    void DrawSteps(string status)
    {
        Steps.Children.Clear();
        string[] names = [TxStatus.Pending, TxStatus.Ongoing, TxStatus.ForConfirmation, TxStatus.Completed];
        var current = status == TxStatus.Cancelled ? -1 : Array.IndexOf(names, status);
        var primary = (Color)Application.Current!.Resources["Primary"];
        for (int i = 0; i < names.Length; i++)
        {
            var done = i <= current;
            var col = new VerticalStackLayout { Spacing = 6 };
            col.Add(new Border
            {
                WidthRequest = 26, HeightRequest = 26, StrokeShape = new Ellipse(), StrokeThickness = 2,
                Stroke = done ? primary : Color.FromArgb("#D5DBD8"), BackgroundColor = done ? primary : Colors.White,
                Content = new Label { Text = done ? "✓" : (i + 1).ToString(), TextColor = done ? Colors.White : Color.FromArgb("#8C9693"), FontSize = 12, FontFamily = "InterBold", HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center },
            });
            col.Add(new Label { Text = names[i] == TxStatus.ForConfirmation ? "For Confirm." : names[i], FontSize = 11, HorizontalTextAlignment = TextAlignment.Center, TextColor = done ? primary : Color.FromArgb("#6B7672"), FontFamily = i == current ? "InterBold" : "Inter" });
            Steps.Add(col, i, 0);
        }
        if (status == TxStatus.Cancelled)
        {
            Steps.Children.Clear();
            Steps.Add(new Label { Text = "✕ This transaction was cancelled.", TextColor = (Color)Application.Current.Resources["Danger"], FontFamily = "InterBold", HorizontalTextAlignment = TextAlignment.Center }, 0, 0);
            Grid.SetColumnSpan((BindableObject)Steps.Children[0], 4);
        }
    }

    void BuildInfo(TxItem t)
    {
        var x = t.Tx; var me = Me;
        string? info = x.Status switch
        {
            TxStatus.Cancelled => "Reason: " + x.CancelReason,
            TxStatus.ForConfirmation when x.CashConfirmedByClient => me.UserId == x.WorkerId ? $"{t.ClientName} says they paid {t.AmountText} in cash. Confirm when you receive it." : "Waiting for the worker to confirm receiving the cash.",
            TxStatus.ForConfirmation => me.UserId == x.ClientId ? "The worker marked this job as done. Check the work, then confirm and pay." : "Waiting for the client to confirm and pay.",
            TxStatus.Pending when x.IsPaid => "Paid in advance. The money is held and released to the worker when the job is completed.",
            _ => null,
        };
        InfoBanner.IsVisible = info is not null; InfoLabel.Text = info;
    }

    // actions
    Button Btn(string text, string style, Func<Task> action)
    {
        var b = new Button { Text = text };
        if (style != "") b.Style = (Style)Application.Current!.Resources[style];
        b.Clicked += async (_, _) => await Busy(action);
        Actions.Add(b);
        return b;
    }

    void BuildActions(TxItem t)
    {
        Actions.Children.Clear();
        var x = t.Tx; var me = Me;
        var open = x.Status is not (TxStatus.Completed or TxStatus.Cancelled);

        if (me.Role == Roles.Admin)
        {
            if (open && x.IsDisputed) Btn("Close dispute (keep the job)", "OutlineButton", CloseDisputeAsync);
            if (open) Btn("Force cancel & refund client", "DangerButton", () => CancelAsync(asAdmin: true));
        }
        else if (me.UserId == x.ClientId)
        {
            if (x.Status == TxStatus.ForConfirmation && !x.CashConfirmedByClient)
                Btn($"Confirm & Pay {t.AmountText}", "", () => Shell.Current.GoToAsync($"pay?id={_id}"));
            if (x.Status is TxStatus.Pending or TxStatus.Ongoing && !x.IsPaid)
                Btn("Pay in advance (Wallet)", "OutlineButton", PayAdvanceAsync);
            if (open && !x.IsDisputed) Btn("Report a problem", "OutlineButton", DisputeAsync);
            if (open && x.Status != TxStatus.ForConfirmation && !x.CashConfirmedByClient) Btn("Cancel booking", "DangerOutlineButton", () => CancelAsync(false));
        }
        else if (me.UserId == x.WorkerId)
        {
            if (x.Status == TxStatus.Pending) Btn("Start Job", "", () => Run(Tx.StartJobAsync(_id, me.UserId), "Job started"));
            if (x.Status == TxStatus.Ongoing) Btn("Mark as Done", "", () => Run(Tx.MarkDoneAsync(_id, me.UserId), "Sent to the client for confirmation"));
            if (x.Status == TxStatus.ForConfirmation && x.CashConfirmedByClient) Btn("Confirm Cash Received", "SuccessButton", () => Run(Tx.ConfirmCashReceivedAsync(_id, me.UserId), "Payment completed"));
            if (x.Status is TxStatus.Pending or TxStatus.Ongoing) Btn("Cancel job", "DangerOutlineButton", () => CancelAsync(false));
        }
        if (x.Status != TxStatus.Cancelled && (me.UserId == x.ClientId || me.UserId == x.WorkerId))
            Btn($"Message {(me.UserId == x.ClientId ? t.WorkerName : t.ClientName).Split(' ')[0]}", "OutlineButton", () => Shell.Current.GoToAsync($"chat?id={_id}")).ImageSource = "ic_m_chat.png";
        if (x.Status == TxStatus.Completed) Btn("View Receipt", "OutlineButton", () => Shell.Current.GoToAsync($"receipt?id={_id}"));
    }

    async Task Run(Task<string?> work, string done)
    {
        if (!await Ok(await work)) return;
        Toast(done);
        await LoadAsync();
    }

    async Task PayAdvanceAsync()
    {
        var bal = await Wallet.GetBalanceAsync(Me.UserId);
        if (!await DisplayAlertAsync("Pay in advance?", $"{_t!.AmountText} will be taken from your wallet (balance {Fmt.Peso(bal)}) and held until the job is done. If the booking is cancelled, it is refunded.", "Pay", "Cancel")) return;
        await Run(Tx.PayInAdvanceAsync(_id, Me.UserId), "Paid · money is held");
    }

    async Task CloseDisputeAsync()
    {
        var note = await DisplayPromptAsync("Close dispute", "Note for the client and worker:", "Close dispute", "Back", maxLength: 200);
        if (note is null) return;
        await Run(Tx.CloseDisputeAsync(_id, note), "Dispute closed");
    }

    async Task DisputeAsync()
    {
        var note = await DisplayPromptAsync("Report a problem", "Describe what went wrong. An admin will review it.", "Submit", "Cancel", maxLength: 200);
        if (note is null) return;
        await Run(Tx.OpenDisputeAsync(_id, Me.UserId, note), "Dispute sent to admin");
    }

    async Task CancelAsync(bool asAdmin)
    {
        var refund = _t!.Tx.IsPaid && _t.Tx.PaymentMethod == PayMethod.Wallet ? $"\n{_t.AmountText} will be refunded to the client's wallet." : "";
        var reason = await DisplayPromptAsync(asAdmin ? "Force cancel" : "Cancel booking", "Reason for cancelling:" + refund, "Confirm", "Back", maxLength: 200);
        if (reason is null) return;
        await Run(Tx.CancelAsync(_id, Me.UserId, reason, asAdmin), "Transaction cancelled" + (refund != "" ? " · refunded" : ""));
    }
}
