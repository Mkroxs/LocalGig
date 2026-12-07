using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class ReceiptPage : BasePage, IQueryAttributable
{
    int _id, _rating = 5;
    public ReceiptPage() => InitializeComponent();
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _id = int.Parse(query["id"].ToString()!);

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    async Task LoadAsync()
    {
        var t = await Tx.GetAsync(_id);
        if (t is null) return;
        TotalLabel.Text = t.AmountText;
        DateLabel.Text = Fmt.When(t.Tx.CompletedAt ?? t.Tx.CreatedAt);
        RefLabel.Text = t.ReferenceNo; GigLabel.Text = t.GigTitle; ClientLabel.Text = t.ClientName; WorkerLabel.Text = t.WorkerName;
        MethodLabel.Text = t.Tx.PaymentMethod; FeeLabel.Text = Fmt.Peso(t.Tx.ServiceFee); NetLabel.Text = t.NetText;

        var canRate = t.Status == TxStatus.Completed && (Me.UserId == t.Tx.ClientId || Me.UserId == t.Tx.WorkerId);
        var rated = canRate && await Gigs.HasReviewedAsync(_id, Me.UserId);
        RateCard.IsVisible = canRate && !rated;
        RatedLabel.IsVisible = rated;
        RateTitle.Text = "Rate " + (Me.UserId == t.Tx.ClientId ? t.WorkerName : t.ClientName);
        DrawStars();
    }

    void DrawStars()
    {
        Stars.Children.Clear();
        for (int i = 1; i <= 5; i++)
        {
            var n = i;
            var star = new Label { Text = i <= _rating ? "★" : "☆", FontSize = 36, TextColor = Color.FromArgb(i <= _rating ? "#F59E0B" : "#C9D0CD") };
            star.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _rating = n; DrawStars(); }) });
            Stars.Children.Add(star);
        }
    }

    async void OnSubmit(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await Ok(await Gigs.AddReviewAsync(_id, Me.UserId, _rating, CommentEditor.Text ?? ""))) return;
        Toast("Thanks for your review!");
        await LoadAsync();
    });

    async void OnDone(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}
