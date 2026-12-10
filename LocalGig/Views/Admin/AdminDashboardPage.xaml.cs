using LocalGig.Models;
using Microsoft.Maui.Controls.Shapes;

namespace LocalGig.Views.Admin;

public partial class AdminDashboardPage : BasePage
{
    public AdminDashboardPage() => InitializeComponent();

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }
    async void OnRefresh(object? sender, EventArgs e) { await LoadAsync(); Refresher.IsRefreshing = false; }

    async Task LoadAsync()
    {
        var s = await Admin.GetStatsAsync();
        SubLabel.Text = "Local Gig · Admin panel · " + Fmt.Day(DateTime.Today);
        UsersLabel.Text = s.Users.ToString(); UsersSub.Text = $"{s.Clients} clients · {s.Workers} workers";
        GigsLabel.Text = s.OpenGigs.ToString(); GigsSub.Text = $"{s.GigsToday} posted today";
        DoneLabel.Text = s.Completed.ToString("#,0");
        FeesLabel.Text = Fmt.Peso(s.Fees);
        DisputeLabel.Text = s.Disputes == 1 ? "⚠ 1 open dispute" : $"⚠ {s.Disputes} open disputes";
        DrawWeek(s.Week);
    }

    void DrawWeek(int[] week)
    {
        WeekChart.Children.Clear();
        var max = Math.Max(1, week.Max());
        var primary = (Color)Application.Current!.Resources["Primary"];
        string[] days = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
        var today = ((int)DateTime.Today.DayOfWeek + 6) % 7;
        for (int i = 0; i < 7; i++)
        {
            var bar = new Border
            {
                HeightRequest = Math.Max(4, 110.0 * week[i] / max), VerticalOptions = LayoutOptions.End,
                BackgroundColor = i == today ? Color.FromArgb("#F59E0B") : primary, StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(6, 6, 0, 0) },
            };
            var stack = new VerticalStackLayout { VerticalOptions = LayoutOptions.End, Spacing = 4 };
            stack.Add(new Label { Text = week[i].ToString(), FontSize = 11, FontFamily = "InterBold", HorizontalOptions = LayoutOptions.Center });
            stack.Add(bar);
            WeekChart.Add(stack, i, 0);
            WeekChart.Add(new Label { Text = days[i], FontSize = 11, HorizontalOptions = LayoutOptions.Center, TextColor = Color.FromArgb("#6B7672"), Margin = new Thickness(0, 6, 0, 0) }, i, 1);
        }
    }

    async void OnDisputes(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//admin/transactions");
    async void OnUsers(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//admin/users");
    async void OnReports(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//admin/reports");
    async void OnLogout(object? sender, TappedEventArgs e)
    {
        if (await DisplayAlertAsync("Log out?", "You can sign in again any time.", "Log Out", "Cancel")) await AppShell.LogoutAsync();
    }
}
