using LocalGig.Models;

namespace LocalGig.Views.Admin;

public partial class AdminGigsPage : BasePage
{
    public AdminGigsPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnMode(object? sender, string m) => await LoadAsync();

    async Task LoadAsync()
    {
        var gigs = Mode.Selected != "Categories";
        GigList.IsVisible = gigs; CatList.IsVisible = !gigs;
        if (gigs) GigList.ItemsSource = await Gigs.GetAllGigsAsync();
        else CatList.ItemsSource = await Admin.GetCategoryItemsAsync();
    }

    async void OnRemove(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not GigItem g) return;
        if (!await DisplayAlertAsync("Remove gig?", $"\"{g.Title}\" will be hidden from workers and the client will be notified.", "Remove", "Cancel")) return;
        if (!await Ok(await Admin.RemoveGigAsync(g.GigId))) return;
        Toast("Gig removed");
        await LoadAsync();
    });

    async void OnAddCategory(object? sender, EventArgs e) => await Busy(async () =>
    {
        var name = await DisplayPromptAsync("New category", "Category name", "Add", "Cancel", "e.g. Carpentry", maxLength: 40);
        if (name is null) return;
        if (!await Ok(await Admin.SaveCategoryAsync(0, name))) return;
        Toast("Category added");
        await LoadAsync();
    });

    async void OnEditCategory(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not CategoryItem c) return;
        var name = await DisplayPromptAsync("Rename category", "Category name", "Save", "Cancel", initialValue: c.Name, maxLength: 40);
        if (name is null) return;
        if (!await Ok(await Admin.SaveCategoryAsync(c.Category.CategoryId, name))) return;
        Toast("Category saved");
        await LoadAsync();
    });

    async void OnDeleteCategory(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (((Button)sender!).CommandParameter is not CategoryItem c) return;
        if (!await DisplayAlertAsync("Delete category?", $"Delete \"{c.Name}\"?", "Delete", "Cancel")) return;
        if (!await Ok(await Admin.DeleteCategoryAsync(c.Category.CategoryId))) return;
        Toast("Category deleted");
        await LoadAsync();
    });
}
