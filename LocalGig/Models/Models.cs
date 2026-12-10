using SQLite;

namespace LocalGig.Models;

public static class Roles
{
    public const string Client = "Client";
    public const string Worker = "Worker";
    public const string Admin = "Admin";
}

public static class GigStatus
{
    public const string Open = "Open";
    public const string Hired = "Hired";
    public const string Ongoing = "Ongoing";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public const string Removed = "Removed";
}

public static class AppStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
}

public static class TxStatus
{
    public const string Pending = "Pending";
    public const string Ongoing = "Ongoing";
    public const string ForConfirmation = "For Confirmation";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class PayMethod
{
    public const string Wallet = "Wallet";
    public const string Cash = "Cash";
}

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement] public int UserId { get; set; }
    [NotNull] public string FullName { get; set; } = "";
    [NotNull, Unique, Collation("NOCASE")] public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    [NotNull] public string PasswordHash { get; set; } = "";
    [NotNull] public string PasswordSalt { get; set; } = "";
    [NotNull, Indexed] public string Role { get; set; } = Roles.Client;
    public string Barangay { get; set; } = "";
    public string PhotoPath { get; set; } = "";
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Ignore] public string Initials => string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => char.IsUpper(w[0])).Take(2).Select(w => w[0]));
}

[Table("WorkerProfiles")]
public class WorkerProfile
{
    [PrimaryKey] public int WorkerId { get; set; }
    public string Skills { get; set; } = "";
    public decimal HourlyRate { get; set; }
    public string Bio { get; set; } = "";
}

[Table("Categories")]
public class Category
{
    [PrimaryKey, AutoIncrement] public int CategoryId { get; set; }
    [NotNull, Unique, Collation("NOCASE")] public string Name { get; set; } = "";
}

[Table("Gigs")]
public class Gig
{
    [PrimaryKey, AutoIncrement] public int GigId { get; set; }
    [Indexed] public int ClientId { get; set; }
    [Indexed] public int CategoryId { get; set; }
    [NotNull] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Budget { get; set; }
    public string Location { get; set; } = "";
    public string Barangay { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime ScheduleDate { get; set; }
    [Indexed] public string Status { get; set; } = GigStatus.Open;
    public int ReportCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

[Table("Applications")]
public class GigApplication
{
    [PrimaryKey, AutoIncrement] public int ApplicationId { get; set; }
    [Indexed] public int GigId { get; set; }
    [Indexed] public int WorkerId { get; set; }
    public decimal ProposedPrice { get; set; }
    public string Message { get; set; } = "";
    public string Status { get; set; } = AppStatus.Pending;
    public DateTime AppliedAt { get; set; } = DateTime.Now;
}

[Table("Transactions")]
public class GigTransaction
{
    [PrimaryKey, AutoIncrement] public int TransactionId { get; set; }
    [NotNull, Unique] public string ReferenceNo { get; set; } = "";
    [Indexed] public int GigId { get; set; }
    [Indexed] public int ClientId { get; set; }
    [Indexed] public int WorkerId { get; set; }
    public decimal Amount { get; set; }
    public decimal ServiceFee { get; set; }
    public string PaymentMethod { get; set; } = "";
    public bool IsPaid { get; set; }
    public bool CashConfirmedByClient { get; set; }
    [Indexed] public string Status { get; set; } = TxStatus.Pending;
    public bool IsDisputed { get; set; }
    public string DisputeNote { get; set; } = "";
    public string CancelReason { get; set; } = "";
    public decimal RefundedAmount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }

    [Ignore] public decimal WorkerNet => Amount - ServiceFee;
}

[Table("TransactionLogs")]
public class TransactionLog
{
    [PrimaryKey, AutoIncrement] public int LogId { get; set; }
    [Indexed] public int TransactionId { get; set; }
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
}

[Table("Wallets")]
public class Wallet
{
    [PrimaryKey] public int UserId { get; set; }
    public decimal Balance { get; set; }
}

[Table("WalletLedger")]
public class WalletEntry
{
    [PrimaryKey, AutoIncrement] public int EntryId { get; set; }
    [Indexed] public int UserId { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = "";
    public string Description { get; set; } = "";
    public int? TransactionId { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}

[Table("Reviews")]
public class Review
{
    [PrimaryKey, AutoIncrement] public int ReviewId { get; set; }
    [Indexed] public int TransactionId { get; set; }
    public int ReviewerId { get; set; }
    [Indexed] public int RevieweeId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

[Table("Notifications")]
public class Notification
{
    [PrimaryKey, AutoIncrement] public int NotificationId { get; set; }
    [Indexed] public int UserId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsRead { get; set; }
    public string? Link { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}

[Table("GigMedia")]
public class GigMedia
{
    [PrimaryKey, AutoIncrement] public int MediaId { get; set; }
    [Indexed] public int GigId { get; set; }
    public string Path { get; set; } = "";
    public bool IsVideo { get; set; }
    public int SortOrder { get; set; }
}

[Table("Messages")]
public class ChatMessage
{
    [PrimaryKey, AutoIncrement] public int MessageId { get; set; }
    [Indexed] public int TransactionId { get; set; }
    [Indexed] public int SenderId { get; set; }
    [Indexed] public int ReceiverId { get; set; }
    public string Text { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}

[Table("UserReports")]
public class UserReport
{
    [PrimaryKey, AutoIncrement] public int ReportId { get; set; }
    [Indexed] public int ReportedUserId { get; set; }
    public int ReporterId { get; set; }
    public string Reason { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
}
