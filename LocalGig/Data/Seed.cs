using LocalGig.Models;
using LocalGig.Services;
using SQLite;

namespace LocalGig.Data;

/// <summary>
/// Demo data for a fresh install (see README for the demo accounts). Dates are relative to today so the
/// dashboard, history and reports always look current.
/// </summary>
public static class Seed
{
    public static Task RunAsync(SQLiteAsyncConnection db) => db.RunInTransactionAsync(c =>
    {
        var now = DateTime.Now;
        DateTime Ago(double days, int hour = 10) => now.Date.AddDays(-days).AddHours(hour);

        User U(string name, string email, string pw, string role, string brgy, string phone)
        {
            var salt = AuthService.NewSalt();
            var u = new User { FullName = name, Email = email, PasswordSalt = salt, PasswordHash = AuthService.Hash(pw, salt), Role = role, Barangay = brgy, Phone = phone, CreatedAt = Ago(40) };
            c.Insert(u);
            return u;
        }
        var admin = U("Local Gig Admin", "admin@localgig.com", "admin123", Roles.Admin, "San Isidro", "09170000000");
        var maria = U("Maria Santos", "maria@localgig.com", "maria123", Roles.Client, "San Isidro", "09171234567");
        var liza = U("Liza Gomez", "liza@localgig.com", "demo123", Roles.Client, "San Isidro", "09181112222");
        var ben = U("Ben Uy", "ben@localgig.com", "demo123", Roles.Client, "Malinis", "09193334444");
        var juan = U("Juan Dela Cruz", "juan@localgig.com", "juan123", Roles.Worker, "San Isidro", "09205556666");
        var pedro = U("Pedro Reyes", "pedro@localgig.com", "demo123", Roles.Worker, "San Isidro", "09217778888");
        var ana = U("Ana Lim", "ana@localgig.com", "demo123", Roles.Worker, "Malinis", "09229990000");
        var mark = U("Mark Tan", "mark@localgig.com", "demo123", Roles.Worker, "Bagong Silang", "09231212121");

        c.Insert(new WorkerProfile { WorkerId = juan.UserId, Skills = "Plumbing,Pipe repair,Water heater", HourlyRate = 350, Bio = "10 years of fixing pipes, faucets, and water heaters around San Isidro." });
        c.Insert(new WorkerProfile { WorkerId = pedro.UserId, Skills = "Delivery,Electrical", HourlyRate = 250, Bio = "Motorbike delivery and basic electrical repairs." });
        c.Insert(new WorkerProfile { WorkerId = ana.UserId, Skills = "Cleaning,Design,Tutoring", HourlyRate = 300, Bio = "Graphic design student. Also offers home cleaning and tutoring." });
        c.Insert(new WorkerProfile { WorkerId = mark.UserId, Skills = "Plumbing", HourlyRate = 200, Bio = "" });

        var cats = new[] { "Plumbing", "Tutoring", "Delivery", "Cleaning", "Electrical", "Design" }.Select(n => { var x = new Category { Name = n }; c.Insert(x); return x; }).ToDictionary(x => x.Name, x => x.CategoryId);

        foreach (var u in new[] { admin, maria, liza, ben, juan, pedro, ana, mark }) c.Insert(new Wallet { UserId = u.UserId, Balance = 0 });
        void Money(User u, decimal amt, string type, string desc, DateTime at, int? tx = null)
        {
            var w = c.Find<Wallet>(u.UserId)!; w.Balance += amt; c.Update(w);
            c.Insert(new WalletEntry { UserId = u.UserId, Amount = amt, Type = type, Description = desc, At = at, TransactionId = tx });
        }
        Money(maria, 2000, "CashIn", "Cash in · GCash (simulated)", Ago(10, 18));
        Money(maria, 1150, "CashIn", "Cash in · GCash (simulated)", Ago(14, 9));
        Money(liza, 1500, "CashIn", "Cash in · GCash (simulated)", Ago(9));
        Money(ben, 3000, "CashIn", "Cash in · GCash (simulated)", Ago(8));

        Gig G(User client, string title, string cat, decimal budget, string loc, string brgy, double inDays, string status, string desc, int reports = 0, double created = 2)
        {
            var g = new Gig { ClientId = client.UserId, CategoryId = cats[cat], Title = title, Budget = budget, Location = loc, Barangay = brgy, ScheduleDate = now.Date.AddDays(inDays).AddHours(9), Status = status, Description = desc, ReportCount = reports, CreatedAt = Ago(created) };
            c.Insert(g); return g;
        }
        int refN = 0;
        GigTransaction T(Gig g, User worker, decimal amount, string status, double createdDaysAgo, string method = "", bool paid = false, string cancel = "", bool dispute = false, string disputeNote = "")
        {
            refN++;
            var t = new GigTransaction
            {
                ReferenceNo = $"LG-{Ago(createdDaysAgo):yyyyMMdd}-{refN:0000}", GigId = g.GigId, ClientId = g.ClientId, WorkerId = worker.UserId,
                Amount = amount, ServiceFee = TransactionService.FeeFor(amount), Status = status, PaymentMethod = method, IsPaid = paid,
                CancelReason = cancel, IsDisputed = dispute, DisputeNote = disputeNote, CreatedAt = Ago(createdDaysAgo, 14),
                CompletedAt = status == TxStatus.Completed ? Ago(createdDaysAgo - 1, 11) : null,
            };
            c.Insert(t);
            c.Insert(new GigApplication { GigId = g.GigId, WorkerId = worker.UserId, ProposedPrice = amount, Status = AppStatus.Accepted, AppliedAt = Ago(createdDaysAgo + 0.5) });
            c.Insert(new TransactionLog { TransactionId = t.TransactionId, Status = TxStatus.Pending, Note = $"{c.Find<User>(g.ClientId)!.FullName} hired {worker.FullName} for {Fmt.Peso(amount)}", At = t.CreatedAt });
            if (status is TxStatus.Ongoing or TxStatus.ForConfirmation or TxStatus.Completed)
                c.Insert(new TransactionLog { TransactionId = t.TransactionId, Status = TxStatus.Ongoing, Note = $"{worker.FullName} started the job", At = t.CreatedAt.AddHours(18) });
            if (status is TxStatus.Completed)
            {
                c.Insert(new TransactionLog { TransactionId = t.TransactionId, Status = TxStatus.ForConfirmation, Note = $"{worker.FullName} marked it as done", At = t.CompletedAt!.Value.AddMinutes(-20) });
                c.Insert(new TransactionLog { TransactionId = t.TransactionId, Status = TxStatus.Completed, Note = $"Paid {Fmt.Peso(amount)} via {method}", At = t.CompletedAt.Value });
            }
            return t;
        }

        // completed jobs (money moved through wallets like the real flow)
        void Done(User client, User worker, string title, string cat, decimal amt, double daysAgo, int stars, string review)
        {
            var g = G(client, title, cat, amt, "Brgy. " + client.Barangay, client.Barangay, -daysAgo + 1, GigStatus.Completed, "", 0, daysAgo + 1);
            var t = T(g, worker, amt, TxStatus.Completed, daysAgo, PayMethod.Wallet, true);
            if (client.UserId == maria.UserId || client.UserId == liza.UserId || client.UserId == ben.UserId)
            {
                var w = c.Find<Wallet>(client.UserId)!;
                if (w.Balance < amt) Money(client, amt, "CashIn", "Cash in · GCash (simulated)", t.CreatedAt.AddHours(-2));
            }
            Money(client, -amt, "Payment", $"Payment · {t.ReferenceNo}", t.CompletedAt!.Value, t.TransactionId);
            Money(worker, t.WorkerNet, "Earning", $"Earning · {title}", t.CompletedAt.Value, t.TransactionId);
            Money(admin, t.ServiceFee, "Fee", $"Service fee 5% · {t.ReferenceNo}", t.CompletedAt.Value, t.TransactionId);
            c.Insert(new Review { TransactionId = t.TransactionId, ReviewerId = client.UserId, RevieweeId = worker.UserId, Rating = stars, Comment = review, CreatedAt = t.CompletedAt.Value.AddHours(1) });
            c.Insert(new Review { TransactionId = t.TransactionId, ReviewerId = worker.UserId, RevieweeId = client.UserId, Rating = 5, Comment = "Kind and clear instructions.", CreatedAt = t.CompletedAt.Value.AddHours(2) });
        }
        Done(maria, ana, "Birthday tarpaulin design", "Design", 650, 3, 5, "Beautiful design, delivered fast!");
        Done(liza, juan, "Repair water heater", "Plumbing", 1500, 12, 5, "Arrived on time, very professional.");
        Done(ben, juan, "Unclog kitchen sink", "Plumbing", 600, 9, 5, "Fixed it in 20 minutes.");
        Done(ben, pedro, "Install ceiling fan", "Electrical", 900, 6, 4, "Good work, a bit late.");
        Done(liza, ana, "Deep clean 2-bedroom house", "Cleaning", 1200, 5, 5, "Spotless! Will book again.");
        Done(maria, pedro, "Deliver documents to city hall", "Delivery", 250, 2, 5, "Quick and careful.");
        Done(ben, ana, "Math tutor (4 sessions)", "Tutoring", 1600, 1, 4, "My son finally gets fractions.");

        // in-progress jobs
        var tutor = G(maria, "Tutor for Grade 5 Math", "Tutoring", 1200, "Brgy. San Isidro, Purok 1", "San Isidro", 2, GigStatus.Ongoing, "Twice a week, 1 hour each.");
        T(tutor, ana, 1200, TxStatus.Ongoing, 1);
        var grocery = G(maria, "Grocery delivery", "Delivery", 450, "Brgy. San Isidro, Purok 3", "San Isidro", 1, GigStatus.Hired, "Pick up groceries from the public market.");
        var gt = T(grocery, pedro, 450, TxStatus.Pending, 1, PayMethod.Wallet, true);
        Money(maria, -450, "Payment", $"Payment (held) · {gt.ReferenceNo}", gt.CreatedAt.AddMinutes(5), gt.TransactionId);
        var cleaning = G(ben, "House cleaning", "Cleaning", 900, "Brgy. Malinis, Block 4", "Malinis", 2, GigStatus.Ongoing, "Whole house, including windows.");
        var ct = T(cleaning, ana, 900, TxStatus.Ongoing, 1, PayMethod.Wallet, true, dispute: true, disputeNote: "Worker did not show up on the schedule.");
        Money(ben, -900, "Payment", $"Payment (held) · {ct.ReferenceNo}", ct.CreatedAt.AddMinutes(5), ct.TransactionId);
        c.Insert(new TransactionLog { TransactionId = ct.TransactionId, Status = TxStatus.Ongoing, Note = "Dispute opened: Worker did not show up on the schedule.", At = now.AddHours(-3) });

        // open gigs to browse
        var study = G(maria, "Assemble study table", "Design", 500, "Brgy. San Isidro, Purok 3", "San Isidro", 7, GigStatus.Open, "IKEA-style table, all parts included.", 0, 0.5);
        G(liza, "Replace bathroom faucet", "Plumbing", 650, "Brgy. San Isidro, Purok 2", "San Isidro", 4, GigStatus.Open, "New faucet already bought.");
        G(ben, "Faucet and sink check-up", "Plumbing", 500, "Brgy. Malinis, Block 2", "Malinis", 6, GigStatus.Open, "Check for leaks under the sink.");
        G(liza, "Math tutor for Grade 5", "Tutoring", 1200, "Brgy. San Isidro", "San Isidro", 5, GigStatus.Open, "Weekends only.", 0, 0);
        G(ben, "Fix flickering lights", "Electrical", 700, "Brgy. Malinis, Block 4", "Malinis", 3, GigStatus.Open, "Living room and kitchen lights.", 0, 0);
        G(ben, "Sell cheap gadgets, DM me", "Delivery", 50, "Online", "Bagong Silang", 9, GigStatus.Open, "Not a real job.", reports: 4, created: 0);
        c.Insert(new GigApplication { GigId = study.GigId, WorkerId = pedro.UserId, ProposedPrice = 550, Message = "I can do it this weekend." });

        // reports on a worker (for Manage Users)
        foreach (var r in new[] { "Asked for payment outside the app", "Did not show up, kept the deposit", "Rude messages to client" })
            c.Insert(new UserReport { ReportedUserId = mark.UserId, ReporterId = ben.UserId, Reason = r, At = Ago(2) });

        c.Insert(new Notification { UserId = maria.UserId, Title = "Welcome to Local Gig!", Body = "Post your first gig with the + button.", IsRead = true, At = Ago(30) });
        c.Insert(new Notification { UserId = juan.UserId, Title = "New gig near you", Body = "Replace bathroom faucet · ₱650.00", At = now.AddHours(-1) });
    });
}
