using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        // pages opened on top of the tabs
        Routing.RegisterRoute("register", typeof(Views.Auth.RegisterPage));
        Routing.RegisterRoute("editgig", typeof(Views.Client.PostGigPage));
        Routing.RegisterRoute("applicants", typeof(Views.Client.ApplicantsPage));
        Routing.RegisterRoute("gigdetails", typeof(Views.Worker.GigDetailsPage));
        Routing.RegisterRoute("workerprofile", typeof(Views.Worker.WorkerProfilePage));
        Routing.RegisterRoute("transaction", typeof(Views.Shared.TransactionDetailPage));
        Routing.RegisterRoute("pay", typeof(Views.Shared.PayPage));
        Routing.RegisterRoute("receipt", typeof(Views.Shared.ReceiptPage));
        Routing.RegisterRoute("history", typeof(Views.Shared.HistoryPage));
        Routing.RegisterRoute("notifications", typeof(Views.Shared.NotificationsPage));
        Loaded += async (_, _) => await RestoreAsync();
    }

    async Task RestoreAsync()
    {
        var user = await ServiceHelper.Auth.RestoreSessionAsync();
        if (user is not null) await GoHomeAsync(user);
    }

    /// <summary>Opens the tab bar for the user's role.</summary>
    public static Task GoHomeAsync(User user) => Current.GoToAsync(user.Role switch
    {
        Roles.Admin => "//admin/dashboard",
        Roles.Worker => "//worker/find",
        _ => "//client/home",
    });

    public static async Task LogoutAsync()
    {
        ServiceHelper.Auth.Logout();
        await Current.GoToAsync("//login");
    }
}
