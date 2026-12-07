using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig.Views.Worker;

public partial class GigDetailsPage : BasePage, IQueryAttributable
{
    int _gigId;
    public GigDetailsPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _gigId = int.Parse(query["gigId"].ToString()!);

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    async Task LoadAsync()
    {
        var g = await Gigs.GetGigItemAsync(_gigId, Me.UserId);
        if (g is null) return;
        CatLabel.Text = g.CategoryName; Pill.Text = g.Status;
        TitleLabel.Text = g.Title; BudgetLabel.Text = g.BudgetText;
        WhenLabel.Text = Fmt.When(g.Gig.ScheduleDate);
        WhereLabel.Text = $"{g.Gig.Location}, Brgy. {g.Gig.Barangay}";
        AppsLabel.Text = g.ApplicantText;
        DescLabel.Text = string.IsNullOrWhiteSpace(g.Gig.Description) ? "No description." : g.Gig.Description;
        ClientName.Text = g.ClientName;
        ClientAvatar.Initials = string.Concat(g.ClientName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0]));
        ClientRating.Text = g.ClientRating > 0 ? $"Client · ★ {g.ClientRating:0.0}" : "Client · no ratings yet";

        AppliedBanner.IsVisible = g.AlreadyApplied;
        ApplyCard.IsVisible = !g.AlreadyApplied && g.Status == GigStatus.Open;
        if (string.IsNullOrEmpty(PriceEntry.Text)) PriceEntry.Text = g.Gig.Budget.ToString("0.##");
    }

    void OnPriceChanged(object? sender, TextChangedEventArgs e)
    {
        var p = ParseMoney(e.NewTextValue) ?? 0;
        var fee = TransactionService.FeeFor(p);
        NetLabel.Text = $"You receive {Fmt.Peso(p - fee)} after the 5% service fee ({Fmt.Peso(fee)}).";
    }

    async void OnApply(object? sender, EventArgs e) => await Busy(async () =>
    {
        var error = await Gigs.ApplyAsync(_gigId, Me.UserId, ParseMoney(PriceEntry.Text) ?? 0, MessageEditor.Text ?? "");
        if (!await Ok(error)) return;
        Toast("Application sent");
        await LoadAsync();
    });
}
