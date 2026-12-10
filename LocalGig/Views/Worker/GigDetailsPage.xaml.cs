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
        if (g is null) { await Ok("This gig is no longer available.", "Not found"); await Shell.Current.GoToAsync(".."); return; }
        CatLabel.Text = g.CategoryName; Pill.Text = g.Status;
        TitleLabel.Text = g.Title; BudgetLabel.Text = g.BudgetText;
        WhenLabel.Text = Fmt.When(g.Gig.ScheduleDate);
        var full = g.Gig.ClientId == Me.UserId || Me.Role == Roles.Admin || g.Gig.Location == "Online";
        WhereLabel.Text = full ? g.Gig.Location : $"Brgy. {g.Gig.Barangay}, General Santos City";
        WhereNote.IsVisible = !full;
        AppsLabel.Text = g.ApplicantText;
        var media = await Gigs.GetMediaAsync(_gigId);
        MediaRow.Children.Clear();
        var fullW = Width > 0 ? Width - 72 : DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density - 72;
        foreach (var m in media) MediaRow.Add(Views.MediaTiles.Tile(m, media.Count == 1 ? fullW : 220, media.Count == 1 ? fullW * 0.62 : 150, async () => await Views.MediaTiles.OpenAsync(m)));
        MediaScroll.IsVisible = media.Count > 0;
        DescLabel.Text = string.IsNullOrWhiteSpace(g.Gig.Description) ? "No description." : g.Gig.Description;
        ClientName.Text = g.ClientName;
        ClientAvatar.Initials = string.Concat(g.ClientName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0]));
        ClientAvatar.Photo = g.ClientPhoto;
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
