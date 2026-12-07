using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class NotificationsPage : BasePage
{
    public record Row(Notification N)
    {
        public bool Unread => !N.IsRead;
        public string When => Fmt.Ago(N.At);
        public Color Bg => N.IsRead ? Colors.White : Color.FromArgb("#F2FAF7");
    }

    public NotificationsPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        List.ItemsSource = (await Notes.GetAsync(Me.UserId)).Select(n => new Row(n)).ToList();
        await Notes.MarkAllReadAsync(Me.UserId);   // shown once as unread, then marked read
    }
}
