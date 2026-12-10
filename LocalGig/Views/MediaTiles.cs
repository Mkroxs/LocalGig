using LocalGig.Models;
using Microsoft.Maui.Controls.Shapes;

namespace LocalGig.Views;

public static class MediaTiles
{
    public static View Tile(GigMedia m, double w, double h, Action onTap, Action? onRemove = null)
    {
        var grid = new Grid { WidthRequest = w, HeightRequest = h };
        if (m.IsVideo)
        {
            grid.BackgroundColor = Color.FromArgb("#1B2421");
            grid.Add(new Border
            {
                WidthRequest = 44, HeightRequest = 44, StrokeShape = new Ellipse(), StrokeThickness = 0, BackgroundColor = Color.FromArgb("#66000000"),
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
                Content = new Image { Source = "ic_w_play.png", WidthRequest = 24, HeightRequest = 24 },
            });
            grid.Add(new Label { Text = "Video", TextColor = Colors.White, FontSize = 11, FontFamily = "InterBold", Margin = new Thickness(8, 0, 0, 6), VerticalOptions = LayoutOptions.End });
        }
        else grid.Add(new Image { Source = ImageSource.FromFile(m.Path), Aspect = Aspect.AspectFill });

        if (onRemove is not null)
        {
            var x = new Border
            {
                WidthRequest = 26, HeightRequest = 26, StrokeShape = new Ellipse(), StrokeThickness = 0, BackgroundColor = Color.FromArgb("#B3000000"),
                HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, Margin = 6,
                Content = new Label { Text = "✕", TextColor = Colors.White, FontSize = 12, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center },
            };
            x.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onRemove) });
            grid.Add(x);
        }
        var tile = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = grid };
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return tile;
    }

    public static async Task OpenAsync(GigMedia m)
    {
        if (m.IsVideo)
        {
            try { await Launcher.Default.OpenAsync(new OpenFileRequest("Play video", new ReadOnlyFile(m.Path, "video/*"))); }
            catch { await Shell.Current.DisplayAlertAsync("Can't play video", "No video player was found on this phone.", "OK"); }
        }
        else
            await Shell.Current.GoToAsync("photo", new Dictionary<string, object> { ["path"] = m.Path });
    }
}
