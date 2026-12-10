namespace LocalGig.Views;

public class PasswordToggle : ImageButton
{
    public PasswordToggle()
    {
        Source = "ic_g_eye.png";
        WidthRequest = HeightRequest = 40;
        Padding = 9;
        BackgroundColor = Colors.Transparent;
        VerticalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(this, "Show password");
        Clicked += (_, _) =>
        {
            if ((Parent as Layout)?.Children.OfType<Entry>().FirstOrDefault() is not { } entry) return;
            entry.IsPassword = !entry.IsPassword;
            Source = entry.IsPassword ? "ic_g_eye.png" : "ic_g_eye_off.png";
            SemanticProperties.SetDescription(this, entry.IsPassword ? "Show password" : "Hide password");
        };
    }
}
