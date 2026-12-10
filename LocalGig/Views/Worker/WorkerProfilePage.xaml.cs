using LocalGig.Models;

namespace LocalGig.Views.Worker;

public partial class WorkerProfilePage : BasePage
{
    WorkerProfile _profile = new();
    public WorkerProfilePage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _profile = await Gigs.GetProfileAsync(Me.UserId);
        Av.Initials = Me.Initials; Av.Photo = Me.PhotoPath; NameLabel.Text = Me.FullName;
        var r = await Gigs.GetRatingAsync(Me.UserId);
        RatingLabel.Text = r > 0 ? $"★ {r:0.0} · {await Gigs.GetReviewCountAsync(Me.UserId)} reviews" : "No reviews yet";
        SkillsEntry.Text = _profile.Skills.Replace(",", ", ");
        RateEntry.Text = _profile.HourlyRate > 0 ? _profile.HourlyRate.ToString("0.##") : "";
        BioEditor.Text = _profile.Bio;
    }

    void OnSkillsChanged(object? sender, TextChangedEventArgs e) =>
        SkillPreview.SetItems((e.NewTextValue ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    async void OnSave(object? sender, EventArgs e) => await Busy(async () =>
    {
        _profile.WorkerId = Me.UserId;
        _profile.Skills = SkillsEntry.Text ?? "";
        _profile.HourlyRate = ParseMoney(RateEntry.Text) ?? 0;
        _profile.Bio = (BioEditor.Text ?? "").Trim();
        if (!await Ok(await Gigs.SaveProfileAsync(_profile))) return;
        Toast("Profile saved");
        await Shell.Current.GoToAsync("..");
    });
}
