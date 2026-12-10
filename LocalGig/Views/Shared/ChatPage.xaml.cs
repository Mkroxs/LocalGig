namespace LocalGig.Views.Shared;

public partial class ChatPage : BasePage, IQueryAttributable
{
    int _id;
    IDispatcherTimer? _timer;
    int _count = -1;

    public ChatPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _id = int.Parse(query["id"].ToString()!);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (await Chat.GetHeaderAsync(_id, Me.UserId) is { } h)
        {
            OtherName.Text = h.otherName; OtherAv.Initials = h.otherInitials; OtherAv.Photo = h.otherPhoto;
            GigLabel.Text = $"{h.gigTitle} · {h.reference}";
            InputBar.IsVisible = !h.closed; ClosedLabel.IsVisible = h.closed;
        }
        await LoadAsync();
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Tick += async (_, _) => await LoadAsync();
        _timer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
    }

    async Task LoadAsync()
    {
        var list = await Chat.GetMessagesAsync(_id, Me.UserId);
        if (list.Count == _count) return;
        _count = list.Count;
        List.ItemsSource = list;
        EmptyLabel.IsVisible = list.Count == 0;
        if (list.Count > 0) List.ScrollTo(list.Count - 1, position: ScrollToPosition.End, animate: false);
        await Chat.MarkReadAsync(_id, Me.UserId);
    }

    async void OnSend(object? sender, EventArgs e)
    {
        var text = MessageEntry.Text ?? "";
        if (text.Trim().Length == 0) return;
        if (!await Ok(await Chat.SendAsync(_id, Me.UserId, text))) return;
        MessageEntry.Text = "";
        await LoadAsync();
    }
}
