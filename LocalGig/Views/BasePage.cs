using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig.Views;

public class BasePage : ContentPage
{
    protected User Me => ServiceHelper.Auth.CurrentUser ?? new User();
    protected static GigService Gigs => ServiceHelper.Gigs;
    protected static TransactionService Tx => ServiceHelper.Tx;
    protected static WalletService Wallet => ServiceHelper.Wallet;
    protected static NotificationService Notes => ServiceHelper.Notes;
    protected static AdminService Admin => ServiceHelper.Admin;
    protected static AuthService Auth => ServiceHelper.Auth;

    bool _busy;

    protected async Task Busy(Func<Task> work)
    {
        if (_busy) return;
        _busy = true;
        try { await work(); }
        catch (Exception e) { await DisplayAlert("Something went wrong", e.Message, "OK"); }
        finally { _busy = false; }
    }

    protected async Task<bool> Ok(string? error, string title = "Can't do that")
    {
        if (error is null) return true;
        await DisplayAlert(title, error, "OK");
        return false;
    }

    protected static void Toast(string message)
    {
#if ANDROID
        Android.Widget.Toast.MakeText(Platform.CurrentActivity, message, Android.Widget.ToastLength.Short)?.Show();
#endif
    }

    protected static decimal? ParseMoney(string? text) =>
        decimal.TryParse((text ?? "").Replace("₱", "").Replace(",", "").Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
}
