using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace LocalGig;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density,
    ScreenOrientation = ScreenOrientation.Portrait)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        AndroidX.AppCompat.App.AppCompatDelegate.DefaultNightMode = AndroidX.AppCompat.App.AppCompatDelegate.ModeNightNo;
        base.OnCreate(null);
        if (Window is { } window)
        {
#pragma warning disable CA1422
            window.SetStatusBarColor(Android.Graphics.Color.White);
#pragma warning restore CA1422
            if (WindowCompat.GetInsetsController(window, window.DecorView) is { } insets) insets.AppearanceLightStatusBars = true;
        }
    }
}
