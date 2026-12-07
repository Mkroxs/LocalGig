using LocalGig.Data;
using LocalGig.Models;
using SQLite;

namespace LocalGig.Services;

/// <summary>
/// The transaction module. A transaction is created when a client accepts a worker and moves
/// Pending → Ongoing → For Confirmation → Completed (or Cancelled). Every step that touches more than
/// one table runs inside ONE database transaction: if any step throws, SQLite rolls everything back.
/// </summary>
public class TransactionService(AppDatabase database)
{
    public const decimal FeeRate = 0.05m;

    /// <summary>A rule broken inside a database transaction: the transaction is rolled back and the message is shown.</summary>
    public class RuleException(string message) : Exception(message);

    private async Task<string?> RunAsync(Action<SQLiteConnection> work)
    {
        try { await database.RunInTransactionAsync(work); return null; }
        catch (RuleException e) { return e.Message; }
        catch (Exception e) { return "Something went wrong, nothing was saved. (" + e.Message + ")"; }
    }

    public static decimal FeeFor(decimal amount) => Math.Round(amount * FeeRate, 2);

    // ---------- helpers used inside transactions (sync connection) ----------
    private static GigTransaction Load(SQLiteConnection c, int txId) => c.Find<GigTransaction>(txId) ?? throw new RuleException("Transaction not found.");
    private static void Log(SQLiteConnection c, GigTransaction tx, string note) => c.Insert(new TransactionLog { TransactionId = tx.TransactionId, Status = tx.Status, Note = note });
    private static void Notify(SQLiteConnection c, int userId, string title, string body) => c.Insert(new Notification { UserId = userId, Title = title, Body = body });
    private static string Name(SQLiteConnection c, int userId) => c.Find<User>(userId)?.FullName ?? "Someone";
    private static string GigTitle(SQLiteConnection c, int gigId) => c.Find<Gig>(gigId)?.Title ?? "your gig";
    private static int PlatformId(SQLiteConnection c) => c.Table<User>().Where(u => u.Role == Roles.Admin).OrderBy(u => u.UserId).First().UserId;

    private static void MoveMoney(SQLiteConnection c, int userId, decimal amount, string type, string description, int? txId, bool allowNegative = false)
    {
        var w = c.Find<Wallet>(userId) ?? new Wallet { UserId = userId };
        if (!allowNegative && w.Balance + amount < 0)
            throw new RuleException($"Insufficient wallet balance. You need {Fmt.Peso(-amount)} but have {Fmt.Peso(w.Balance)}. Cash in {Fmt.Peso(-amount - w.Balance)} to continue.");
        w.Balance += amount;
        c.InsertOrReplace(w);
        c.Insert(new WalletEntry { UserId = userId, Amount = amount, Type = type, Description = description, TransactionId = txId });
    }

    private static string NextReference(SQLiteConnection c)
    {
        var prefix = "LG-" + DateTime.Now.ToString("yyyyMMdd") + "-";
        var n = c.ExecuteScalar<int>("SELECT IFNULL(MAX(TransactionId), 0) FROM Transactions") + 1;
        return prefix + n.ToString("0000");
    }

    // ---------- 1) client accepts an applicant → transaction created (Pending) ----------
    public async Task<(string? error, int txId)> AcceptApplicationAsync(int applicationId, int clientId)
    {
        int txId = 0;
        var error = await RunAsync(c =>
        {
            var app = c.Find<GigApplication>(applicationId) ?? throw new RuleException("Application not found.");
            var gig = c.Find<Gig>(app.GigId) ?? throw new RuleException("Gig not found.");
            if (gig.ClientId != clientId) throw new RuleException("This is not your gig.");
            if (gig.Status != GigStatus.Open || app.Status != AppStatus.Pending) throw new RuleException("This gig already has a hired worker.");

            app.Status = AppStatus.Accepted; c.Update(app);
            foreach (var other in c.Table<GigApplication>().Where(a => a.GigId == gig.GigId && a.ApplicationId != applicationId && a.Status == AppStatus.Pending).ToList())
            {
                other.Status = AppStatus.Rejected; c.Update(other);                // others auto-rejected
                Notify(c, other.WorkerId, "Application not selected", $"Another worker was hired for \"{gig.Title}\".");
            }
            gig.Status = GigStatus.Hired; c.Update(gig);

            var tx = new GigTransaction
            {
                ReferenceNo = NextReference(c), GigId = gig.GigId, ClientId = clientId, WorkerId = app.WorkerId,
                Amount = app.ProposedPrice, ServiceFee = FeeFor(app.ProposedPrice), Status = TxStatus.Pending,
            };
            c.Insert(tx);
            txId = tx.TransactionId;
            Log(c, tx, $"{Name(c, clientId)} hired {Name(c, app.WorkerId)} for {Fmt.Peso(tx.Amount)}");
            Notify(c, app.WorkerId, "You're hired!", $"{Name(c, clientId)} accepted your application for \"{gig.Title}\". Ref {tx.ReferenceNo}.");
        });
        return (error, txId);
    }

    // ---------- 2) worker starts the job (Ongoing) ----------
    public Task<string?> StartJobAsync(int txId, int workerId) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.WorkerId != workerId) throw new RuleException("This is not your job.");
        if (tx.Status != TxStatus.Pending) throw new RuleException("Only Pending jobs can be started.");
        tx.Status = TxStatus.Ongoing; c.Update(tx);
        var gig = c.Find<Gig>(tx.GigId); if (gig is not null) { gig.Status = GigStatus.Ongoing; c.Update(gig); }
        Log(c, tx, $"{Name(c, workerId)} started the job");
        Notify(c, tx.ClientId, "Job started", $"{Name(c, workerId)} started \"{GigTitle(c, tx.GigId)}\".");
    });

    // ---------- 3) worker marks it done (For Confirmation) ----------
    public Task<string?> MarkDoneAsync(int txId, int workerId) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.WorkerId != workerId) throw new RuleException("This is not your job.");
        if (tx.Status != TxStatus.Ongoing) throw new RuleException("Only Ongoing jobs can be marked as done.");
        tx.Status = TxStatus.ForConfirmation; c.Update(tx);
        Log(c, tx, $"{Name(c, workerId)} marked it as done");
        Notify(c, tx.ClientId, "Please confirm the work", $"{Name(c, workerId)} marked \"{GigTitle(c, tx.GigId)}\" as done. Confirm and pay.");
    });

    // ---------- optional: client pays in advance from the wallet (money is held) ----------
    public Task<string?> PayInAdvanceAsync(int txId, int clientId) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.ClientId != clientId) throw new RuleException("This is not your transaction.");
        if (tx.IsPaid) throw new RuleException("This transaction is already paid.");
        if (tx.Status is not (TxStatus.Pending or TxStatus.Ongoing)) throw new RuleException("You can only pay in advance before the job is done.");
        MoveMoney(c, clientId, -tx.Amount, "Payment", $"Payment (held) · {tx.ReferenceNo}", tx.TransactionId);
        tx.IsPaid = true; tx.PaymentMethod = PayMethod.Wallet; c.Update(tx);
        Log(c, tx, $"Paid {Fmt.Peso(tx.Amount)} in advance via Wallet (held until done)");
    });

    // ---------- 4) client confirms the work and pays ----------
    /// <summary>
    /// Wallet: charge the client (unless paid in advance), credit the worker 95%, record the 5% platform fee,
    /// set the status to Completed — all in ONE database transaction. Cash: the client confirms paying in
    /// person; the job completes when the worker confirms receiving it.
    /// </summary>
    public Task<string?> ConfirmAndPayAsync(int txId, int clientId, string method) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.ClientId != clientId) throw new RuleException("This is not your transaction.");
        if (tx.Status != TxStatus.ForConfirmation) throw new RuleException("The worker hasn't marked this job as done yet.");

        if (method == PayMethod.Cash && !tx.IsPaid)
        {
            tx.PaymentMethod = PayMethod.Cash; tx.CashConfirmedByClient = true; c.Update(tx);
            Log(c, tx, $"{Name(c, clientId)} confirmed paying {Fmt.Peso(tx.Amount)} in cash");
            Notify(c, tx.WorkerId, "Confirm cash received", $"{Name(c, clientId)} says they paid {Fmt.Peso(tx.Amount)} in cash for \"{GigTitle(c, tx.GigId)}\".");
            return;
        }

        if (!tx.IsPaid) MoveMoney(c, clientId, -tx.Amount, "Payment", $"Payment · {tx.ReferenceNo}", tx.TransactionId);       // debit client
        MoveMoney(c, tx.WorkerId, tx.WorkerNet, "Earning", $"Earning · {GigTitle(c, tx.GigId)}", tx.TransactionId);             // credit worker
        MoveMoney(c, PlatformId(c), tx.ServiceFee, "Fee", $"Service fee 5% · {tx.ReferenceNo}", tx.TransactionId);             // platform fee
        tx.IsPaid = true; tx.PaymentMethod = PayMethod.Wallet;
        Complete(c, tx, $"Paid {Fmt.Peso(tx.Amount)} via Wallet");
    });

    // ---------- 4b) cash: the worker confirms receiving the money ----------
    public Task<string?> ConfirmCashReceivedAsync(int txId, int workerId) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.WorkerId != workerId) throw new RuleException("This is not your job.");
        if (tx.Status != TxStatus.ForConfirmation || !tx.CashConfirmedByClient) throw new RuleException("The client hasn't confirmed a cash payment yet.");
        // the worker holds the cash, so the 5% fee is taken from the worker's wallet
        MoveMoney(c, workerId, -tx.ServiceFee, "Fee", $"Service fee 5% (cash job) · {tx.ReferenceNo}", tx.TransactionId, allowNegative: true);
        MoveMoney(c, PlatformId(c), tx.ServiceFee, "Fee", $"Service fee 5% · {tx.ReferenceNo}", tx.TransactionId);
        tx.IsPaid = true;
        Complete(c, tx, $"Cash {Fmt.Peso(tx.Amount)} received by {Name(c, workerId)}");
    });

    private static void Complete(SQLiteConnection c, GigTransaction tx, string note)
    {
        tx.Status = TxStatus.Completed; tx.CompletedAt = DateTime.Now; c.Update(tx);
        var gig = c.Find<Gig>(tx.GigId); if (gig is not null) { gig.Status = GigStatus.Completed; c.Update(gig); }
        Log(c, tx, note);
        Notify(c, tx.WorkerId, "Payment received", $"{Fmt.Peso(tx.WorkerNet)} for \"{GigTitle(c, tx.GigId)}\" (after 5% fee).");
        Notify(c, tx.ClientId, "Job completed", $"Receipt {tx.ReferenceNo} · {Fmt.Peso(tx.Amount)}. Don't forget to rate {Name(c, tx.WorkerId)}.");
    }

    // ---------- cancel (client or worker) / force refund (admin): refund if already paid ----------
    public Task<string?> CancelAsync(int txId, int byUserId, string reason, bool asAdmin = false) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (!asAdmin && byUserId != tx.ClientId && byUserId != tx.WorkerId) throw new RuleException("This is not your transaction.");
        if (tx.Status is TxStatus.Completed or TxStatus.Cancelled) throw new RuleException("This transaction is already closed.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) throw new RuleException("Please give a reason (at least 5 characters).");

        if (tx.IsPaid && tx.PaymentMethod == PayMethod.Wallet)
        {
            MoveMoney(c, tx.ClientId, tx.Amount, "Refund", $"Refund · {tx.ReferenceNo}", tx.TransactionId);
            tx.RefundedAmount = tx.Amount;
        }
        tx.Status = TxStatus.Cancelled; tx.CancelReason = reason.Trim(); tx.IsDisputed = false; c.Update(tx);
        var gig = c.Find<Gig>(tx.GigId); if (gig is not null) { gig.Status = GigStatus.Cancelled; c.Update(gig); }
        var who = asAdmin ? "Admin" : Name(c, byUserId);
        Log(c, tx, $"Cancelled by {who}: {tx.CancelReason}" + (tx.RefundedAmount > 0 ? $" · {Fmt.Peso(tx.RefundedAmount)} refunded" : ""));
        var body = $"\"{GigTitle(c, tx.GigId)}\" was cancelled. Reason: {tx.CancelReason}" + (tx.RefundedAmount > 0 ? $" {Fmt.Peso(tx.RefundedAmount)} refunded to the client's wallet." : "");
        Notify(c, tx.ClientId, "Booking cancelled", body);
        Notify(c, tx.WorkerId, "Booking cancelled", body);
    });

    public Task<string?> OpenDisputeAsync(int txId, int clientId, string note) => RunAsync(c =>
    {
        var tx = Load(c, txId);
        if (tx.ClientId != clientId) throw new RuleException("This is not your transaction.");
        if (tx.Status is TxStatus.Completed or TxStatus.Cancelled) throw new RuleException("This transaction is already closed.");
        if (string.IsNullOrWhiteSpace(note)) throw new RuleException("Please describe the problem.");
        tx.IsDisputed = true; tx.DisputeNote = note.Trim(); c.Update(tx);
        Log(c, tx, "Dispute opened: " + tx.DisputeNote);
        Notify(c, PlatformId(c), "New dispute", $"{tx.ReferenceNo}: {tx.DisputeNote}");
    });

    // ---------- reading ----------
    public async Task<TxItem?> GetAsync(int txId) => (await ToItemsAsync([await (await database.GetAsync()).FindAsync<GigTransaction>(txId)])).FirstOrDefault();

    public async Task<List<TxItem>> GetForUserAsync(int userId, string? status = null, DateTime? from = null, DateTime? to = null)
    {
        var db = await database.GetAsync();
        var list = await db.Table<GigTransaction>().Where(t => t.ClientId == userId || t.WorkerId == userId).OrderByDescending(t => t.CreatedAt).ToListAsync();
        return await ToItemsAsync(Filter(list, status, from, to));
    }

    public async Task<List<TxItem>> GetAllAsync(string? status = null, DateTime? from = null, DateTime? to = null, string? search = null)
    {
        var db = await database.GetAsync();
        var list = Filter(await db.Table<GigTransaction>().OrderByDescending(t => t.CreatedAt).ToListAsync(), status, from, to);
        var items = await ToItemsAsync(list);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            items = items.Where(i => i.ReferenceNo.Contains(s, StringComparison.OrdinalIgnoreCase) || i.ClientName.Contains(s, StringComparison.OrdinalIgnoreCase)
                || i.WorkerName.Contains(s, StringComparison.OrdinalIgnoreCase) || i.GigTitle.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return items.OrderByDescending(i => i.IsDisputed).ToList();
    }

    private static List<GigTransaction> Filter(List<GigTransaction> list, string? status, DateTime? from, DateTime? to)
    {
        if (status == "Disputed") list = list.Where(t => t.IsDisputed && t.Status is not (TxStatus.Completed or TxStatus.Cancelled)).ToList();
        else if (!string.IsNullOrEmpty(status) && status != "All") list = list.Where(t => t.Status == status).ToList();
        if (from.HasValue) list = list.Where(t => t.CreatedAt >= from.Value.Date).ToList();
        if (to.HasValue) list = list.Where(t => t.CreatedAt < to.Value.Date.AddDays(1)).ToList();
        return list;
    }

    private async Task<List<TxItem>> ToItemsAsync(IEnumerable<GigTransaction?> txs)
    {
        var db = await database.GetAsync();
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var gigs = (await db.Table<Gig>().ToListAsync()).ToDictionary(g => g.GigId);
        var cats = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.CategoryId, c => c.Name);
        return txs.Where(t => t is not null).Select(t =>
        {
            var g = gigs.GetValueOrDefault(t!.GigId);
            return new TxItem
            {
                Tx = t, GigTitle = g?.Title ?? "(removed gig)",
                ClientName = users.GetValueOrDefault(t.ClientId)?.FullName ?? "", WorkerName = users.GetValueOrDefault(t.WorkerId)?.FullName ?? "",
                CategoryName = g is null ? "" : cats.GetValueOrDefault(g.CategoryId, ""), Schedule = g?.ScheduleDate ?? t.CreatedAt,
                Location = g is null ? "" : $"{g.Location}",
            };
        }).ToList();
    }

    public async Task<List<LogItem>> GetLogsAsync(int txId)
    {
        var db = await database.GetAsync();
        var logs = await db.Table<TransactionLog>().Where(l => l.TransactionId == txId).OrderBy(l => l.At).ToListAsync();
        return logs.Select(l => new LogItem { Status = l.Status, Note = l.Note, WhenText = Fmt.When(l.At) }).ToList();
    }
}
