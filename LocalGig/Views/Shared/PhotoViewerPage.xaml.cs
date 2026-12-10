namespace LocalGig.Views.Shared;

public partial class PhotoViewerPage : ContentPage, IQueryAttributable
{
    public PhotoViewerPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("path", out var p)) Photo.Source = ImageSource.FromFile(p.ToString());
    }
}
