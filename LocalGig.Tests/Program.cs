using LocalGig.Data; using LocalGig.Models; using LocalGig.Services;

int fails = 0;
void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) fails++; }

Directory.CreateDirectory(FileSystem.AppDataDirectory);
var db = new AppDatabase(); await db.ResetAsync();
var notes = new NotificationService(db); var auth = new AuthService(db); var gigs = new GigService(db, notes);
var tx = new TransactionService(db); var wallet = new WalletService(db); var admin = new AdminService(db, notes);
var c = await db.GetAsync();

Check(await c.Table<User>().CountAsync() >= 8, "seed: users created");
Check((await c.Table<Gig>().Where(g => g.Location != "Online").ToListAsync()).All(g => Math.Abs(g.Latitude - 6.1) < 0.2 && Math.Abs(g.Longitude - 125.17) < 0.2), "every gig has a map pin in GenSan");

Check(await c.Table<GigTransaction>().CountAsync() >= 9, "seed: transactions created");
var (maria, e1) = await auth.LoginAsync("maria@localgig.com", "maria123"); Check(maria is not null, "login maria " + e1);
var (bad, e2) = await auth.LoginAsync("maria@localgig.com", "wrong"); Check(bad is null && e2 is not null, "wrong password rejected");
var (caps, _) = await auth.LoginAsync("  Maria@LocalGig.com ", "maria123"); Check(caps is not null, "email is not case sensitive");
var (juan, _) = await auth.LoginAsync("JUAN@localgig.com", "juan123"); Check(juan is not null, "login is case-insensitive on email");
var (adm, _) = await auth.LoginAsync("admin@localgig.com", "admin123"); Check(adm?.Role == Roles.Admin, "admin login");
var (dup, e3) = await auth.RegisterAsync("Test User", "maria@localgig.com", "09171234567", "San Isidro", "secret1", Roles.Client); Check(dup is null, "duplicate email rejected: " + e3);
var (nu, e4) = await auth.RegisterAsync("Nora Reyes", "nora@test.com", "09171234567", "Poblacion", "secret1", Roles.Worker); Check(nu is not null, "register worker " + e4);
Check(await wallet.GetBalanceAsync(nu!.UserId) == 0, "new user has wallet at 0");
var seededStats = await admin.GetStatsAsync(); Check(seededStats.Users > 0, $"dashboard stats: users={seededStats.Users} open={seededStats.OpenGigs} done={seededStats.Completed} fees={seededStats.Fees} disputes={seededStats.Disputes}");

var cats = await gigs.GetCategoriesAsync();
var gig = new Gig { ClientId = maria!.UserId, CategoryId = cats[0].CategoryId, Title = "Fix leaking faucet", Budget = 800, Location = "Purok 3", Barangay = "San Isidro", ScheduleDate = DateTime.Now.AddDays(1) };
Check(await gigs.SaveGigAsync(gig) is null, "post gig");
Check(await gigs.SaveGigAsync(new Gig { ClientId = maria.UserId, Title = "x" }) is not null, "invalid gig rejected");
Check(await gigs.ApplyAsync(gig.GigId, juan!.UserId, 800, "I can do it") is null, "juan applies");
Check(await gigs.ApplyAsync(gig.GigId, juan.UserId, 800, "again") is not null, "duplicate application rejected");
Check(await gigs.SaveProfileAsync(new LocalGig.Models.WorkerProfile { WorkerId = juan.UserId, Skills = ", ,", HourlyRate = 300 }) is not null, "profile needs a skill");
Check(await gigs.SaveProfileAsync(new LocalGig.Models.WorkerProfile { WorkerId = juan.UserId, Skills = "Plumbing", HourlyRate = 5_000_000 }) is not null, "profile rate cap");
Check(await gigs.ApplyAsync(gig.GigId, nu.UserId, 750, "me too") is null, "nora applies");
var apps = await gigs.GetApplicantsAsync(gig.GigId); Check(apps.Count == 2, "2 applicants");
var (ae, txId) = await tx.AcceptApplicationAsync(apps.First(a => a.App.WorkerId == juan.UserId).ApplicationId, maria.UserId);
Check(ae is null && txId > 0, "accept → transaction created " + ae);
var t = (await tx.GetAsync(txId))!; Check(t.Status == TxStatus.Pending && t.ReferenceNo.StartsWith("LG-" + DateTime.Now.ToString("yyyyMMdd")), "Pending with ref " + t.ReferenceNo);
Check((await gigs.GetApplicantsAsync(gig.GigId)).Single(a => a.App.WorkerId == nu.UserId).Status == AppStatus.Rejected, "other applicant auto-rejected");
Check(await tx.MarkDoneAsync(txId, juan.UserId) is not null, "cannot mark done before start");
Check(await tx.StartJobAsync(txId, nu.UserId) is not null, "other worker cannot start");
Check(await tx.StartJobAsync(txId, juan.UserId) is null, "start → Ongoing");
Check(await tx.MarkDoneAsync(txId, juan.UserId) is null, "done → For Confirmation");
Check(await tx.CancelAsync(txId, maria.UserId, "Changed my mind") is not null, "client cannot cancel after work is done");
var m0 = await wallet.GetBalanceAsync(maria.UserId); var j0 = await wallet.GetBalanceAsync(juan.UserId); var a0 = await wallet.GetBalanceAsync(adm!.UserId);
Check(await tx.ConfirmAndPayAsync(txId, maria.UserId, PayMethod.Wallet) is null, "pay via wallet");
Check(await wallet.GetBalanceAsync(maria.UserId) == m0 - 800, "client debited 800");
Check(await wallet.GetBalanceAsync(juan.UserId) == j0 + 760, "worker credited 760");
Check(await wallet.GetBalanceAsync(adm.UserId) == a0 + 40, "platform fee 40");
t = (await tx.GetAsync(txId))!; Check(t.Status == TxStatus.Completed && t.Tx.CompletedAt != null, "Completed");
Check((await tx.GetLogsAsync(txId)).Count == 4, "4 timeline entries");
Check(await gigs.AddReviewAsync(txId, maria.UserId, 5, "Great") is null, "review added");
Check(await gigs.AddReviewAsync(txId, maria.UserId, 4, "again") is not null, "second review rejected");

var g2 = new Gig { ClientId = maria.UserId, CategoryId = cats[0].CategoryId, Title = "Big renovation job", Budget = 900000, Location = "Purok 1", Barangay = "San Isidro", ScheduleDate = DateTime.Now.AddDays(2) };
await gigs.SaveGigAsync(g2); await gigs.ApplyAsync(g2.GigId, juan.UserId, 900000, "");
var (_, tx2) = await tx.AcceptApplicationAsync((await gigs.GetApplicantsAsync(g2.GigId))[0].ApplicationId, maria.UserId);
await tx.StartJobAsync(tx2, juan.UserId); await tx.MarkDoneAsync(tx2, juan.UserId);
m0 = await wallet.GetBalanceAsync(maria.UserId); j0 = await wallet.GetBalanceAsync(juan.UserId); a0 = await wallet.GetBalanceAsync(adm.UserId);
var entries0 = await c.Table<WalletEntry>().CountAsync();
var perr = await tx.ConfirmAndPayAsync(tx2, maria.UserId, PayMethod.Wallet);
Check(perr?.StartsWith("Insufficient") == true, "insufficient balance error: " + perr);
Check(await wallet.GetBalanceAsync(maria.UserId) == m0 && await wallet.GetBalanceAsync(juan.UserId) == j0 && await wallet.GetBalanceAsync(adm.UserId) == a0, "rollback: no balance changed");
Check(await c.Table<WalletEntry>().CountAsync() == entries0, "rollback: no ledger rows written");
Check((await tx.GetAsync(tx2))!.Status == TxStatus.ForConfirmation, "rollback: still For Confirmation");

Check(await tx.ConfirmCashReceivedAsync(tx2, juan.UserId) is not null, "worker can't confirm cash before client");
Check(await tx.ConfirmAndPayAsync(tx2, maria.UserId, PayMethod.Cash) is null, "client confirms cash");
Check(await tx.ConfirmCashReceivedAsync(tx2, juan.UserId) is null, "worker confirms cash");
Check(await wallet.GetBalanceAsync(juan.UserId) == j0 - 45000 && await wallet.GetBalanceAsync(adm.UserId) == a0 + 45000, "cash: fee moved worker → platform");
Check(await wallet.GetBalanceAsync(maria.UserId) == m0, "cash: client wallet untouched");

var g3 = new Gig { ClientId = maria.UserId, CategoryId = cats[1].CategoryId, Title = "Math tutor 2 hours", Budget = 500, Location = "Home", Barangay = "San Isidro", ScheduleDate = DateTime.Now.AddDays(3) };
await gigs.SaveGigAsync(g3); await gigs.ApplyAsync(g3.GigId, nu.UserId, 500, "");
var (_, tx3) = await tx.AcceptApplicationAsync((await gigs.GetApplicantsAsync(g3.GigId))[0].ApplicationId, maria.UserId);
await wallet.CashInAsync(maria.UserId, 1000);
m0 = await wallet.GetBalanceAsync(maria.UserId);
Check(await tx.PayInAdvanceAsync(tx3, maria.UserId) is null && await wallet.GetBalanceAsync(maria.UserId) == m0 - 500, "pay in advance holds 500");
Check(await tx.CloseDisputeAsync(tx3, "Looks fine") is not null, "cannot close a dispute that is not open");
Check(await tx.OpenDisputeAsync(tx3, maria.UserId, "Worker is late") is null && await tx.CloseDisputeAsync(tx3, "Worker arrived, all good") is null && !(await tx.GetAsync(tx3))!.IsDisputed, "admin closes a dispute");
Check(await tx.CancelAsync(tx3, maria.UserId, "no") is not null, "cancel needs a reason");
Check(await tx.CancelAsync(tx3, maria.UserId, "Schedule changed") is null, "cancel");
Check(await wallet.GetBalanceAsync(maria.UserId) == m0 && (await tx.GetAsync(tx3))!.Tx.RefundedAmount == 500, "refund back to client");
Check(await wallet.CashInAsync(maria.UserId, 50) is not null, "cash in below minimum rejected");

Check((await tx.GetAllAsync("Disputed")).Count >= 1, "admin: disputed filter");
Check((await tx.GetForUserAsync(maria.UserId, null, DateTime.Today, DateTime.Today)).Count >= 3, "history date filter");
var rep = await admin.GetReportAsync(DateTime.Today.AddDays(-27), DateTime.Today); Check(rep.count > 0 && rep.top.Count > 0, $"report: {rep.count} done, revenue {rep.revenue}, {rep.categories.Count} categories");
Check((await gigs.SearchOpenGigsAsync(juan.UserId, "tutor", null, null, null, null)).All(g => g.Status == GigStatus.Open), "search returns only open gigs");
Check(await admin.SetBlockedAsync(nu.UserId, true) is null && (await auth.LoginAsync("nora@test.com", "secret1")).user is null, "blocked user can't sign in");
Check(await admin.DeleteCategoryAsync(cats[0].CategoryId) is not null, "used category can't be deleted");
Check(await wallet.TotalEarnedAsync(juan.UserId) > 0, "worker total earned");
var chat = new ChatService(db);
var ct = await c.Table<GigTransaction>().Where(t => t.WorkerId == juan.UserId && t.Status == TxStatus.Pending).FirstAsync();
var before = await chat.UnreadCountAsync(ct.ClientId);
Check(await chat.SendAsync(ct.TransactionId, juan.UserId, "On my way") is null && await chat.UnreadCountAsync(ct.ClientId) == before + 1, "chat: worker message reaches client");
Check(await chat.SendAsync(ct.TransactionId, nu.UserId, "hi") is not null, "chat: outsiders can't send");
Check(await chat.SendAsync(ct.TransactionId, juan.UserId, "   ") is not null, "chat: empty message rejected");
await chat.MarkReadAsync(ct.TransactionId, ct.ClientId);
Check((await chat.GetThreadsAsync(ct.ClientId)).Single(t => t.TransactionId == ct.TransactionId).Unread == 0, "chat: marked read and listed");
var mg = (await c.Table<GigMedia>().FirstAsync()).GigId;
Check(await gigs.SetMediaAsync(mg, Enumerable.Range(0, 7).Select(i => new GigMedia { Path = $"p{i}.jpg" }).ToList()) is not null, "media: more than 6 rejected");
Check(await gigs.SetMediaAsync(mg, [new GigMedia { Path = "a.jpg" }, new GigMedia { Path = "b.mp4", IsVideo = true }]) is null && (await gigs.GetMediaAsync(mg)).Count == 2, "media: photos and videos saved");
Console.WriteLine(fails == 0 ? "\nALL PASSED" : $"\n{fails} FAILED");
