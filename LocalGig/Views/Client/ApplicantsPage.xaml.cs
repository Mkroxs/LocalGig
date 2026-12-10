using LocalGig.Models;

namespace LocalGig.Views.Client;

public partial class ApplicantsPage : BasePage, IQueryAttributable
{
    int _gigId;
    public ApplicantsPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _gigId = int.Parse(query["gigId"].ToString()!);

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    async Task LoadAsync()
    {
        var gig = await Gigs.GetGigItemAsync(_gigId);
        if (gig is null) { await Ok("This gig is no longer available.", "Not found"); await Shell.Current.GoToAsync(".."); return; }
        GigTitle.Text = gig.Title; GigMeta.Text = gig.MetaText + " · " + gig.ScheduleText; GigCount.Text = gig.ApplicantText;
        List.ItemsSource = await Gigs.GetApplicantsAsync(_gigId);
    }

    async void OnAccept(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not ApplicationItem a) return;
        var fee = Services.TransactionService.FeeFor(a.App.ProposedPrice);
        if (!await DisplayAlertAsync($"Hire {a.WorkerName}?",
            $"A transaction will be created for {a.PriceText}.\nService fee (5%): {Fmt.Peso(fee)} · Worker receives {Fmt.Peso(a.App.ProposedPrice - fee)}.\nOther applicants will be notified.",
            "Hire", "Cancel")) return;
        var (error, txId) = await Tx.AcceptApplicationAsync(a.ApplicationId, Me.UserId);
        if (!await Ok(error)) return;
        Toast("Worker hired · transaction created");
        await Shell.Current.GoToAsync($"../transaction?id={txId}");
    });

    async void OnReject(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not ApplicationItem a) return;
        if (!await DisplayAlertAsync("Reject applicant?", $"{a.WorkerName} will be notified.", "Reject", "Cancel")) return;
        if (await Ok(await Gigs.RejectApplicationAsync(a.ApplicationId))) await LoadAsync();
    });
}
