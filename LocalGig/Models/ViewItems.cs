namespace LocalGig.Models;

public static class Fmt
{
    public static string Peso(decimal v) => "₱" + v.ToString("#,##0.00");
    public static string PesoSigned(decimal v) => (v >= 0 ? "+" : "−") + Peso(Math.Abs(v));
    public static string When(DateTime d) => d.ToString("MMM d, yyyy · h:mm tt");
    public static string Day(DateTime d) => d.ToString("MMM d, yyyy");
    public static string Ago(DateTime d)
    {
        var s = DateTime.Now - d;
        if (s.TotalMinutes < 1) return "Just now";
        if (s.TotalMinutes < 60) return $"{(int)s.TotalMinutes}m ago";
        if (s.TotalHours < 24) return $"{(int)s.TotalHours}h ago";
        if (s.TotalDays < 7) return $"{(int)s.TotalDays}d ago";
        return Day(d);
    }
}

public class GigItem
{
    public Gig Gig { get; set; } = new();
    public string CategoryName { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string ClientPhoto { get; set; } = "";
    public double ClientRating { get; set; }
    public int ApplicantCount { get; set; }
    public bool AlreadyApplied { get; set; }

    public int GigId => Gig.GigId;
    public string Title => Gig.Title;
    public string Status => Gig.Status;
    public string BudgetText => Fmt.Peso(Gig.Budget);
    public string MetaText => $"{CategoryName} · {Fmt.Peso(Gig.Budget)}";
    public string ScheduleText => $"{Fmt.When(Gig.ScheduleDate)} · {Gig.Barangay}";
    public string ClientLine => $"{ClientName} · Brgy. {Gig.Barangay}";
    public string ApplicantText => ApplicantCount == 1 ? "1 applicant" : $"{ApplicantCount} applicants";
    public bool CanEdit => Gig.Status == GigStatus.Open;
    public bool IsReported => Gig.ReportCount > 0;
    public string ReportText => $"Reported ×{Gig.ReportCount}";
}

public class ApplicationItem
{
    public GigApplication App { get; set; } = new();
    public string GigTitle { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string WorkerName { get; set; } = "";
    public string WorkerInitials { get; set; } = "";
    public string WorkerPhoto { get; set; } = "";
    public string WorkerSkills { get; set; } = "";
    public double WorkerRating { get; set; }
    public int WorkerJobs { get; set; }

    public int ApplicationId => App.ApplicationId;
    public string Status => App.Status;
    public string PriceText => Fmt.Peso(App.ProposedPrice);
    public string AppliedText => "Applied " + Fmt.When(App.AppliedAt);
    public string WorkerLine => $"★ {WorkerRating:0.0} · {WorkerJobs} jobs done";
    public string ClientLine => $"{ClientName} · Proposed {Fmt.Peso(App.ProposedPrice)}";
    public bool IsPending => App.Status == AppStatus.Pending;
}

public class TxItem
{
    public GigTransaction Tx { get; set; } = new();
    public string GigTitle { get; set; } = "";
    public string ClientName { get; set; } = "";
    public string WorkerName { get; set; } = "";
    public string ClientPhoto { get; set; } = "";
    public string WorkerPhoto { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public DateTime Schedule { get; set; }
    public string Location { get; set; } = "";

    public int TransactionId => Tx.TransactionId;
    public string ReferenceNo => Tx.ReferenceNo;
    public string Status => Tx.Status;
    public string AmountText => Fmt.Peso(Tx.Amount);
    public string FeeText => "−" + Fmt.Peso(Tx.ServiceFee);
    public string NetText => Fmt.Peso(Tx.WorkerNet);
    public string PartiesText => $"{ClientName} → {WorkerName}";
    public string MethodText => string.IsNullOrEmpty(Tx.PaymentMethod) ? "Not paid yet" : Tx.PaymentMethod + (Tx.IsPaid && Tx.Status != TxStatus.Completed && Tx.Status != TxStatus.Cancelled ? " (paid in advance)" : "");
    public string CreatedText => "Created " + Fmt.When(Tx.CreatedAt);
    public string ScheduleText => $"{Fmt.When(Schedule)} · {Location}";
    public bool IsDisputed => Tx.IsDisputed && Tx.Status != TxStatus.Cancelled && Tx.Status != TxStatus.Completed;
}

public class LogItem
{
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
    public string WhenText { get; set; } = "";
}

public class LedgerItem
{
    public WalletEntry Entry { get; set; } = new();
    public string AmountText => Fmt.PesoSigned(Entry.Amount);
    public bool IsIn => Entry.Amount >= 0;
    public string Description => Entry.Description;
    public string WhenText => Fmt.When(Entry.At);
}

public class ReviewItem
{
    public string ReviewerName { get; set; } = "";
    public string ReviewerInitials { get; set; } = "";
    public string ReviewerPhoto { get; set; } = "";
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime At { get; set; }
    public string StarsText => new string('★', Rating) + new string('☆', 5 - Rating);
    public string WhenText => Fmt.Day(At);
}

public class UserItem
{
    public User User { get; set; } = new();
    public int ReportCount { get; set; }
    public string Name => User.FullName;
    public string Initials => User.Initials;
    public string Photo => User.PhotoPath;
    public string Role => User.Role;
    public string Sub => ReportCount > 0 ? $"{User.Email} · {ReportCount} reports" : User.Email;
    public string StatusText => User.IsBlocked ? "Blocked" : "Active";
    public string ActionText => User.IsBlocked ? "Unblock" : "Block";
    public bool CanBlock => User.Role != Roles.Admin;
}

public class CategoryItem
{
    public Category Category { get; set; } = new();
    public int GigCount { get; set; }
    public string Name => Category.Name;
    public string CountText => GigCount == 1 ? "1 gig" : $"{GigCount} gigs";
}

public class BarItem
{
    public string Label { get; set; } = "";
    public string ValueText { get; set; } = "";
    public double Fraction { get; set; }
    public double MaxWidth { get; set; } = 220;
    public double BarWidth => Math.Max(4, Fraction * MaxWidth);
    public Color BarColor { get; set; } = Color.FromArgb("#0E7C66");
}

public class TopWorkerItem
{
    public int Rank { get; set; }
    public string Name { get; set; } = "";
    public string Initials { get; set; } = "";
    public string Photo { get; set; } = "";
    public string Sub { get; set; } = "";
    public string EarnedText { get; set; } = "";
}

public class ChatThreadItem
{
    public int TransactionId { get; set; }
    public string OtherName { get; set; } = "";
    public string OtherInitials { get; set; } = "";
    public string OtherPhoto { get; set; } = "";
    public string GigTitle { get; set; } = "";
    public string LastText { get; set; } = "";
    public DateTime LastAt { get; set; }
    public int Unread { get; set; }
    public string Preview => string.IsNullOrEmpty(LastText) ? "Say hello to start the conversation" : LastText;
    public string WhenText => LastAt == default ? "" : LastAt.Date == DateTime.Today ? LastAt.ToString("h:mm tt") : LastAt.ToString("MMM d");
    public bool HasUnread => Unread > 0;
    public string UnreadText => Unread > 9 ? "9+" : Unread.ToString();
}

public class MessageItem
{
    public string Text { get; set; } = "";
    public bool IsMine { get; set; }
    public DateTime At { get; set; }
    public string TimeText => At.Date == DateTime.Today ? At.ToString("h:mm tt") : At.ToString("MMM d · h:mm tt");
    public LayoutOptions Align => IsMine ? LayoutOptions.End : LayoutOptions.Start;
    public Color Bubble => Color.FromArgb(IsMine ? "#0E7C66" : "#FFFFFF");
    public Color Ink => IsMine ? Colors.White : Color.FromArgb("#1B2421");
    public Color SubInk => Color.FromArgb(IsMine ? "#C9EFE5" : "#8C9693");
    public Thickness Gap => IsMine ? new Thickness(56, 3, 12, 3) : new Thickness(12, 3, 56, 3);
}
