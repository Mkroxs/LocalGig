using LocalGig.Models;

namespace LocalGig.Views.Client;

/// <summary>Post a new gig (Post tab) or edit an Open one (route "editgig?gigId=").</summary>
public partial class PostGigPage : BasePage, IQueryAttributable
{
    List<Category> _cats = [];
    Gig _gig = new();
    bool _editing, _loaded;

    public PostGigPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("gigId", out var v) && int.TryParse(v?.ToString(), out var id)) { _editing = true; _gig = new Gig { GigId = id }; }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        _cats = await Gigs.GetCategoriesAsync();
        CategoryChips.SetItems(_cats.Select(c => c.Name));
        if (_editing && await Gigs.GetGigAsync(_gig.GigId) is { } g)
        {
            _gig = g;
            Title = "Edit Gig"; SaveButton.Text = "Save Changes";
            TitleEntry.Text = g.Title; BudgetEntry.Text = g.Budget.ToString("0.##"); LocationEntry.Text = g.Location; BrgyEntry.Text = g.Barangay;
            DateBox.Date = g.ScheduleDate.Date; TimeBox.Time = g.ScheduleDate.TimeOfDay; DescEditor.Text = g.Description;
            CategoryChips.Select(_cats.FirstOrDefault(c => c.CategoryId == g.CategoryId)?.Name ?? "", false);
        }
        else Clear();
    }

    void Clear()
    {
        _gig = new Gig();
        TitleEntry.Text = BudgetEntry.Text = LocationEntry.Text = DescEditor.Text = "";
        BrgyEntry.Text = Me.Barangay;
        DateBox.MinimumDate = DateTime.Today;
        DateBox.Date = DateTime.Today.AddDays(1); TimeBox.Time = new TimeSpan(9, 0, 0);
        ErrorLabel.IsVisible = false;
        if (_cats.Count > 0) CategoryChips.Select(_cats[0].Name, false);
    }

    async void OnSave(object? sender, EventArgs e) => await Busy(async () =>
    {
        _gig.ClientId = Me.UserId;
        _gig.Title = TitleEntry.Text ?? "";
        _gig.CategoryId = _cats.FirstOrDefault(c => c.Name == CategoryChips.Selected)?.CategoryId ?? 0;
        _gig.Budget = ParseMoney(BudgetEntry.Text) ?? 0;
        _gig.Location = (LocationEntry.Text ?? "").Trim();
        _gig.Barangay = (BrgyEntry.Text ?? "").Trim();
        _gig.ScheduleDate = DateBox.Date + TimeBox.Time;
        _gig.Description = (DescEditor.Text ?? "").Trim();

        var error = await Gigs.SaveGigAsync(_gig);
        ErrorLabel.Text = error; ErrorLabel.IsVisible = error is not null;
        if (error is not null) return;

        if (_editing) { Toast("Gig updated"); await Shell.Current.GoToAsync(".."); }
        else { Toast("Gig posted successfully"); Clear(); await Shell.Current.GoToAsync("//client/mygigs"); }
    });
}
