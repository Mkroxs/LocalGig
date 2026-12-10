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
    protected static ChatService Chat => ServiceHelper.Chat;

    bool _busy;

    protected static void HideKeyboard()
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        var view = activity?.CurrentFocus ?? activity?.Window?.DecorView;
        if (view is not null && activity?.GetSystemService(Android.Content.Context.InputMethodService) is Android.Views.InputMethods.InputMethodManager imm)
        {
            imm.HideSoftInputFromWindow(view.WindowToken, 0);
            view.ClearFocus();
        }
#endif
    }

    protected async Task Busy(Func<Task> work)
    {
        if (_busy) return;
        _busy = true;
        try { await work(); }
        catch (Exception e) { await DisplayAlertAsync("Something went wrong", e.Message, "OK"); }
        finally { _busy = false; }
    }

    protected async Task<bool> Ok(string? error, string title = "Can't do that")
    {
        if (error is null) return true;
        await DisplayAlertAsync(title, error, "OK");
        return false;
    }

    protected static void Toast(string message)
    {
#if ANDROID
        Android.Widget.Toast.MakeText(Platform.CurrentActivity, message, Android.Widget.ToastLength.Short)?.Show();
#endif
    }

    protected static decimal? ParseMoney(string? text) =>
        decimal.TryParse((text ?? "").Replace("₱", "").Replace(",", "").Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v) ? Math.Round(v, 2) : null;
}
