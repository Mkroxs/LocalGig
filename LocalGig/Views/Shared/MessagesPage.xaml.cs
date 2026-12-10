namespace LocalGig.Views.Shared;

public partial class MessagesPage : BasePage
{
    public MessagesPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        List.ItemsSource = await Chat.GetThreadsAsync(Me.UserId);
    }

    async void OnOpen(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is int id) await Shell.Current.GoToAsync($"chat?id={id}");
    }
}
