using LocalGig.Models;
using LocalGig.Services;

namespace LocalGig;

public partial class AppShell : Shell
{
    public AppShell(User? user = null)
    {
        InitializeComponent();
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
        Routing.RegisterRoute("editprofile", typeof(Views.Shared.EditProfilePage));
        Routing.RegisterRoute("changepassword", typeof(Views.Shared.ChangePasswordPage));
        Routing.RegisterRoute("messages", typeof(Views.Shared.MessagesPage));
        Routing.RegisterRoute("chat", typeof(Views.Shared.ChatPage));
        Routing.RegisterRoute("photo", typeof(Views.Shared.PhotoViewerPage));
        if (user is not null) CurrentItem = Items.First(i => i.Route == HomeTab(user));
    }

    static string HomeTab(User user) => user.Role switch
    {
        Roles.Admin => "admin",
        Roles.Worker => "worker",
        _ => "client",
    };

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
