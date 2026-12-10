using Android.App;
using Android.Runtime;

namespace LocalGig;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership)
    {
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
        {
            Android.Util.Log.Error("LocalGig", e.Exception.ToString());
            e.Handled = true;
            Android.Widget.Toast.MakeText(this, "Something went wrong. Please try again.", Android.Widget.ToastLength.Short)?.Show();
        };
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
