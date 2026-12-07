namespace LocalGig.Services;

/// <summary>Gives pages access to the registered services.</summary>
public static class ServiceHelper
{
    public static IServiceProvider Services { get; set; } = default!;
    public static T Get<T>() where T : notnull => Services.GetRequiredService<T>();

    public static AuthService Auth => Get<AuthService>();
    public static GigService Gigs => Get<GigService>();
    public static TransactionService Tx => Get<TransactionService>();
    public static WalletService Wallet => Get<WalletService>();
    public static NotificationService Notes => Get<NotificationService>();
    public static AdminService Admin => Get<AdminService>();
}
