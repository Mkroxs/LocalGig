using LocalGig.Models;

namespace LocalGig.Views.Worker;

public partial class FindGigsPage : BasePage
{
    List<Category> _cats = [];
    public FindGigsPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        HelloLabel.Text = "Hi, " + Me.FullName.Split(' ')[0] + "!";
        SubLabel.Text = "Find gigs near Brgy. " + Me.Barangay;
        if (_cats.Count == 0)
        {
            _cats = await Gigs.GetCategoriesAsync();
            CategoryChips.SetItems(new[] { "All" }.Concat(_cats.Select(c => c.Name)));
        }
        UnreadDot.IsVisible = await Notes.UnreadCountAsync(Me.UserId) > 0;
        await LoadAsync();
    }

    async Task LoadAsync()
    {
        var cat = _cats.FirstOrDefault(c => c.Name == CategoryChips.Selected)?.CategoryId;
        var list = await Gigs.SearchOpenGigsAsync(Me.UserId, SearchEntry.Text, cat, BrgyEntry.Text, ParseMoney(MinEntry.Text), ParseMoney(MaxEntry.Text));
        List.ItemsSource = list;
        CountLabel.Text = list.Count == 1 ? "1 open gig" : $"{list.Count} open gigs";
    }

    async void OnSearch(object? sender, EventArgs e) => await LoadAsync();
    async void OnCategory(object? sender, string c) => await LoadAsync();
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async void OnClear(object? sender, EventArgs e)
    {
        SearchEntry.Text = BrgyEntry.Text = MinEntry.Text = MaxEntry.Text = "";
        CategoryChips.Select("All", false);
        await LoadAsync();
    }

    void OnToggleFilters(object? sender, TappedEventArgs e)
    {
        FilterBox.IsVisible = !FilterBox.IsVisible;
        FilterToggle.Text = (FilterBox.IsVisible ? "▾" : "▸") + " More filters (barangay, budget)";
    }

    async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is GigItem g) await Shell.Current.GoToAsync($"gigdetails?gigId={g.GigId}");
    }

    async void OnBell(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("notifications");
}
