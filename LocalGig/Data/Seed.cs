using LocalGig.Models;
using LocalGig.Services;
using SQLite;

namespace LocalGig.Data;

public static class Seed
{
    public static Task RunAsync(SQLiteAsyncConnection db) => db.RunInTransactionAsync(c =>
    {
        var now = DateTime.Now;
        DateTime Ago(double days, int hour = 10) => days < 1 ? now.AddDays(-days) : now.Date.AddDays(-days).AddHours(hour);

        // users
        User U(string name, string email, string pw, string role, string brgy, string phone)
        {
            var salt = AuthService.NewSalt();
            var u = new User { FullName = name, Email = email, PasswordSalt = salt, PasswordHash = AuthService.Hash(pw, salt), Role = role, Barangay = brgy, Phone = phone, PhotoPath = role == Roles.Admin ? "av_admin.png" : $"av_{email.Split('@')[0]}.jpg", CreatedAt = Ago(40) };
            c.Insert(u);
            return u;
        }
        var admin = U("Local Gig Admin", "admin@localgig.com", "admin123", Roles.Admin, "San Isidro", "09170000000");
        var maria = U("Maria Santos", "maria@localgig.com", "maria123", Roles.Client, "San Isidro", "09171234567");
        var liza = U("Liza Gomez", "liza@localgig.com", "demo123", Roles.Client, "San Isidro", "09181112222");
        var ben = U("Ben Uy", "ben@localgig.com", "demo123", Roles.Client, "Lagao", "09193334444");
        var juan = U("Juan Dela Cruz", "juan@localgig.com", "juan123", Roles.Worker, "San Isidro", "09205556666");
        var pedro = U("Pedro Reyes", "pedro@localgig.com", "demo123", Roles.Worker, "San Isidro", "09217778888");
        var ana = U("Ana Lim", "ana@localgig.com", "demo123", Roles.Worker, "Lagao", "09229990000");
        var mark = U("Mark Tan", "mark@localgig.com", "demo123", Roles.Worker, "Calumpang", "09231212121");
        var carlo = U("Carlo Mendoza", "carlo@localgig.com", "demo123", Roles.Client, "Labangal", "09241313131");
        var teresa = U("Teresa Lopez", "teresa@localgig.com", "demo123", Roles.Client, "Conel", "09251414141");
        var rico = U("Rico Villanueva", "rico@localgig.com", "demo123", Roles.Worker, "Dadiangas South", "09261515151");
        var grace = U("Grace Bautista", "grace@localgig.com", "demo123", Roles.Worker, "Fatima", "09271616161");
        var noel = U("Noel Abad", "noel@localgig.com", "demo123", Roles.Worker, "Apopong", "09281717171");
        var joy = U("Joy Fernandez", "joy@localgig.com", "demo123", Roles.Worker, "Bula", "09291818181");
        var kevin = U("Kevin Sy", "kevin@localgig.com", "demo123", Roles.Worker, "Dadiangas West", "09301919191");
        var ramon = U("Ramon Diaz", "ramon@localgig.com", "demo123", Roles.Worker, "Tambler", "09312020202");
        var elena = U("Elena Castro", "elena@localgig.com", "demo123", Roles.Worker, "Mabuhay", "09322121212");
        var dennis = U("Dennis Ramos", "dennis@localgig.com", "demo123", Roles.Worker, "City Heights", "09332222222");

        c.Insert(new WorkerProfile { WorkerId = juan.UserId, Skills = "Plumbing,Pipe repair,Water heater", HourlyRate = 350, Bio = "10 years of fixing pipes, faucets, and water heaters around San Isidro." });
        c.Insert(new WorkerProfile { WorkerId = pedro.UserId, Skills = "Delivery & Errands,Electrical,Motorcycle Repair", HourlyRate = 250, Bio = "Motorbike delivery and basic electrical repairs." });
        c.Insert(new WorkerProfile { WorkerId = ana.UserId, Skills = "Cleaning,Graphic Design & Printing,Tutoring", HourlyRate = 300, Bio = "Graphic design student. Also offers home cleaning and tutoring." });
        c.Insert(new WorkerProfile { WorkerId = mark.UserId, Skills = "Plumbing,Hauling & Moving", HourlyRate = 200, Bio = "Plumbing fixes and moving help around Calumpang." });
        void W(User u, string skills, decimal rate, string bio) => c.Insert(new WorkerProfile { WorkerId = u.UserId, Skills = skills, HourlyRate = rate, Bio = bio });
        W(rico, "Aircon & Appliance Repair,Electrical", 400, "Aircon cleaning, freon refill and appliance repair. 8 years in the trade.");
        W(grace, "Babysitting & Elderly Care,Laundry", 180, "Patient caregiver for kids and seniors. Also does laundry and ironing.");
        W(noel, "Carpentry,Construction & Welding", 450, "Cabinets, doors, roof repair and gate welding. Brings own tools.");
        W(joy, "Catering & Cooking,Event Help", 300, "Home cook for birthdays, reunions and town events. Can serve up to 80 guests.");
        W(kevin, "Computer & Phone Repair,Graphic Design & Printing", 350, "IT student. Fixes laptops and phones, and designs posters and tarpaulins.");
        W(ramon, "Fish Port Helper,Hauling & Moving", 150, "Strong and reliable. Early morning work at the fish port is no problem.");
        W(elena, "Gardening & Farm Work,Cleaning", 200, "Yard cleanup, planting and grass cutting. Also does house cleaning.");
        W(dennis, "Motorcycle Repair,Delivery & Errands", 250, "Motorcycle mechanic. Does tune-ups, brakes and home service.");

        var cats = new[]
        {
            "Aircon & Appliance Repair", "Babysitting & Elderly Care", "Carpentry", "Catering & Cooking", "Cleaning",
            "Computer & Phone Repair", "Construction & Welding", "Delivery & Errands", "Electrical", "Event Help",
            "Fish Port Helper", "Gardening & Farm Work", "Graphic Design & Printing", "Hauling & Moving", "Laundry",
            "Motorcycle Repair", "Plumbing", "Tutoring", "Other",
        }.Select(n => { var x = new Category { Name = n }; c.Insert(x); return x; }).ToDictionary(x => x.Name, x => x.CategoryId);

        // wallets
        foreach (var u in new[] { admin, maria, liza, ben, juan, pedro, ana, mark, carlo, teresa, rico, grace, noel, joy, kevin, ramon, elena, dennis }) c.Insert(new Wallet { UserId = u.UserId, Balance = 0 });
        void Money(User u, decimal amt, string type, string desc, DateTime at, int? tx = null)
        {
            var w = c.Find<Wallet>(u.UserId)!; w.Balance += amt; c.Update(w);
            c.Insert(new WalletEntry { UserId = u.UserId, Amount = amt, Type = type, Description = desc, At = at, TransactionId = tx });
        }
        Money(maria, 2000, "CashIn", "Cash in · GCash", Ago(10, 18));
        Money(maria, 2500, "CashIn", "Cash in · GCash", Ago(14, 9));
        Money(liza, 1500, "CashIn", "Cash in · GCash", Ago(9));
        Money(ben, 3000, "CashIn", "Cash in · GCash", Ago(8));

        // gigs and transactions
        Gig G(User client, string title, string cat, decimal budget, string loc, string brgy, double inDays, string status, string desc, int reports = 0, double created = 2)
        {
            var g = new Gig { ClientId = client.UserId, CategoryId = cats[cat], Title = title, Budget = budget, Location = loc, Barangay = brgy, ScheduleDate = now.Date.AddDays(inDays).AddHours(9), Status = status, Description = desc, ReportCount = reports, CreatedAt = Ago(created) };
            if (loc != "Online")
            {
                var (lat, lng) = Places.Center(brgy);
                var h = (uint)title.Aggregate(17, (a, ch) => a * 31 + ch);
                g.Latitude = lat + ((int)(h % 100) - 50) / 12000.0; g.Longitude = lng + ((int)(h / 100 % 100) - 50) / 12000.0;
            }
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

        void Done(User client, User worker, string title, string cat, decimal amt, double daysAgo, int stars, string review)
        {
            var g = G(client, title, cat, amt, "Brgy. " + client.Barangay, client.Barangay, -daysAgo + 1, GigStatus.Completed, "", 0, daysAgo + 1);
            var t = T(g, worker, amt, TxStatus.Completed, daysAgo, PayMethod.Wallet, true);
            if (client.UserId == maria.UserId || client.UserId == liza.UserId || client.UserId == ben.UserId)
            {
                var w = c.Find<Wallet>(client.UserId)!;
                if (w.Balance < amt) Money(client, amt, "CashIn", "Cash in · GCash", t.CreatedAt.AddHours(-2));
            }
            Money(client, -amt, "Payment", $"Payment · {t.ReferenceNo}", t.CompletedAt!.Value, t.TransactionId);
            Money(worker, t.WorkerNet, "Earning", $"Earning · {title}", t.CompletedAt.Value, t.TransactionId);
            Money(admin, t.ServiceFee, "Fee", $"Service fee 5% · {t.ReferenceNo}", t.CompletedAt.Value, t.TransactionId);
            c.Insert(new Review { TransactionId = t.TransactionId, ReviewerId = client.UserId, RevieweeId = worker.UserId, Rating = stars, Comment = review, CreatedAt = t.CompletedAt.Value.AddHours(1) });
            c.Insert(new Review { TransactionId = t.TransactionId, ReviewerId = worker.UserId, RevieweeId = client.UserId, Rating = 5, Comment = "Kind and clear instructions.", CreatedAt = t.CompletedAt.Value.AddHours(2) });
        }
        Done(maria, ana, "Birthday tarpaulin design", "Graphic Design & Printing", 650, 3, 5, "Beautiful design, delivered fast!");
        Done(liza, juan, "Repair water heater", "Plumbing", 1500, 12, 5, "Arrived on time, very professional.");
        Done(ben, juan, "Unclog kitchen sink", "Plumbing", 600, 9, 5, "Fixed it in 20 minutes.");
        Done(ben, pedro, "Install ceiling fan", "Electrical", 900, 6, 4, "Good work, a bit late.");
        Done(liza, ana, "Deep clean 2-bedroom house", "Cleaning", 1200, 5, 5, "Spotless! Will book again.");
        Done(maria, pedro, "Deliver documents to city hall", "Delivery & Errands", 250, 2, 5, "Quick and careful.");
        Done(ben, ana, "Math tutor (4 sessions)", "Tutoring", 1600, 1, 4, "My son finally gets fractions.");
        Done(liza, rico, "Clean and recharge aircon", "Aircon & Appliance Repair", 1300, 7, 5, "Aircon is cold again. Very neat work.");
        Done(maria, noel, "Fix kitchen cabinet doors", "Carpentry", 800, 4, 5, "Doors close perfectly now.");
        Done(ben, joy, "Cook for a family reunion", "Catering & Cooking", 3500, 11, 5, "Everyone loved the food!");
        Done(liza, kevin, "Replace cracked phone screen", "Computer & Phone Repair", 1800, 8, 4, "Good as new, took one day.");
        Done(maria, dennis, "Fix motorcycle brakes", "Motorcycle Repair", 550, 10, 5, "Came to the house, fast and fair price.");
        Done(ben, grace, "Weekend care for grandmother", "Babysitting & Elderly Care", 1200, 13, 5, "Kind and very attentive.");

        var tutor = G(maria, "Tutor for Grade 5 Math", "Tutoring", 1200, "Brgy. San Isidro, Purok 1", "San Isidro", 2, GigStatus.Ongoing, "Twice a week, 1 hour each.");
        T(tutor, ana, 1200, TxStatus.Ongoing, 1);
        var grocery = G(maria, "Grocery delivery", "Delivery & Errands", 450, "Brgy. San Isidro, Purok 3", "San Isidro", 1, GigStatus.Hired, "Pick up groceries from the public market.");
        var gt = T(grocery, pedro, 450, TxStatus.Pending, 1, PayMethod.Wallet, true);
        Money(maria, -450, "Payment", $"Payment (held) · {gt.ReferenceNo}", gt.CreatedAt.AddMinutes(5), gt.TransactionId);
        var faucet = G(maria, "Fix leaking kitchen faucet", "Plumbing", 500, "Brgy. San Isidro, Purok 3, near the chapel", "San Isidro", 1, GigStatus.Hired, "Kitchen faucet keeps dripping. Parts not yet bought.");
        var ft = T(faucet, juan, 500, TxStatus.Pending, 0.3, PayMethod.Cash);
        void Media(Gig g, params string[] files) { for (int i = 0; i < files.Length; i++) c.Insert(new GigMedia { GigId = g.GigId, Path = files[i], SortOrder = i }); }
        Media(faucet, "gig_faucet.jpg");
        // chats
        void Chat(GigTransaction t, double hoursAgo, User from, string text, bool read = true) =>
            c.Insert(new ChatMessage { TransactionId = t.TransactionId, SenderId = from.UserId, ReceiverId = from.UserId == t.ClientId ? t.WorkerId : t.ClientId, Text = text, IsRead = read, At = now.AddHours(-hoursAgo) });
        Chat(ft, 5, maria, "Hi Juan! Thanks for accepting. The house is the blue gate beside the chapel.");
        Chat(ft, 4.8, juan, "Hello! I'll bring a new faucet cartridge just in case.");
        Chat(ft, 4.7, maria, "Okay, perfect. Is 9 AM tomorrow fine?");
        Chat(ft, 1, juan, "Yes, see you at 9 AM. I'll message when I'm on the way.", read: false);
        Chat(gt, 20, maria, "Hi Pedro, I'll send the grocery list here.");
        Chat(gt, 19.5, pedro, "Sure, I'll buy from the public market early in the morning.");
        Chat(gt, 2, maria, "Rice 5 kg, eggs, tuna, and vegetables for soup. Thank you!", read: true);
        Chat(gt, 1.5, pedro, "Noted! I'll send a photo of the receipt.", read: false);
        var cleaning = G(ben, "House cleaning", "Cleaning", 900, "Brgy. Lagao, Purok 4", "Lagao", 2, GigStatus.Ongoing, "Whole house, including windows.");
        var ct = T(cleaning, ana, 900, TxStatus.Ongoing, 1, PayMethod.Wallet, true, dispute: true, disputeNote: "Worker did not show up on the schedule.");
        Money(ben, -900, "Payment", $"Payment (held) · {ct.ReferenceNo}", ct.CreatedAt.AddMinutes(5), ct.TransactionId);
        c.Insert(new TransactionLog { TransactionId = ct.TransactionId, Status = TxStatus.Ongoing, Note = "Dispute opened: Worker did not show up on the schedule.", At = now.AddHours(-3) });

        var study = G(maria, "Assemble study table", "Carpentry", 500, "Brgy. San Isidro, Purok 3", "San Isidro", 7, GigStatus.Open, "Bought from KCC Mall, all parts included.", 0, 0.5);
        var bathroom = G(liza, "Replace bathroom faucet", "Plumbing", 650, "Brgy. San Isidro, Purok 2", "San Isidro", 4, GigStatus.Open, "New faucet already bought.");
        G(ben, "Faucet and sink check-up", "Plumbing", 500, "Brgy. Lagao, Purok 2", "Lagao", 6, GigStatus.Open, "Check for leaks under the sink.");
        G(liza, "Math tutor for Grade 5", "Tutoring", 1200, "Brgy. San Isidro", "San Isidro", 5, GigStatus.Open, "Weekends only.", 0, 0);
        G(ben, "Fix flickering lights", "Electrical", 700, "Brgy. Lagao, Purok 4", "Lagao", 3, GigStatus.Open, "Living room and kitchen lights.", 0, 0);
        var aircon = G(liza, "Aircon cleaning (2 units)", "Aircon & Appliance Repair", 1000, "Brgy. San Isidro, Purok 5", "San Isidro", 2, GigStatus.Open, "Window-type units, bedroom and living room.", 0, 0.3);
        G(ben, "Helpers for fish unloading", "Fish Port Helper", 800, "GenSan Fish Port Complex", "Tambler", 1, GigStatus.Open, "Early morning, 3 AM to 8 AM. Boots provided.", 0, 0.2);
        var cook = G(maria, "Cook for birthday party", "Catering & Cooking", 2500, "Brgy. San Isidro, Purok 1", "San Isidro", 8, GigStatus.Open, "Noodles, spring rolls and grilled tuna for about 40 guests.", 0, 1);
        var motor = G(liza, "Motor tune-up and oil change", "Motorcycle Repair", 600, "Brgy. City Heights", "City Heights", 3, GigStatus.Open, "Honda XRM 125.", 0, 1.5);
        var laundry = G(ben, "Laundry, 2 baskets", "Laundry", 400, "Brgy. Lagao, Purok 4", "Lagao", 1, GigStatus.Open, "Wash, dry and fold. Pick up and drop off.", 0, 0.1);
        var gate = G(carlo, "Repair and weld front gate", "Construction & Welding", 1500, "Brgy. Labangal, Purok 6", "Labangal", 4, GigStatus.Open, "Broken hinge and a cracked bar.", 0, 0.6);
        G(teresa, "Caregiver for grandmother (3 days)", "Babysitting & Elderly Care", 1800, "Brgy. Conel, Purok 2", "Conel", 5, GigStatus.Open, "Daytime only, 8 AM to 5 PM.", 0, 0.8);
        var yard = G(teresa, "Clean up backyard and cut grass", "Gardening & Farm Work", 600, "Brgy. Conel, Purok 2", "Conel", 2, GigStatus.Open, "Medium-size yard, bring a grass cutter.", 0, 1.2);
        G(liza, "Pet sitting for the weekend", "Other", 700, "Brgy. San Isidro, Purok 2", "San Isidro", 6, GigStatus.Open, "Feed and walk 2 dogs while we are away.", 0, 0.4);
        G(maria, "Move furniture to new house", "Hauling & Moving", 1800, "Brgy. San Isidro to Brgy. Calumpang", "San Isidro", 10, GigStatus.Open, "Need a small truck and 2 helpers.", 0, 1);
        G(ben, "Sell cheap gadgets, DM me", "Delivery & Errands", 50, "Online", "Calumpang", 9, GigStatus.Open, "Cheap phones and gadgets. Message me for prices.", reports: 4, created: 0);
        Media(gate, "gig_gate.png");
        Media(aircon, "gig_aircon.jpg");
        Media(cook, "gig_pancit.jpg");
        Media(motor, "gig_motor.jpg");
        Media(laundry, "gig_laundry.jpg");
        Media(yard, "gig_yard.jpg");
        c.Insert(new GigApplication { GigId = study.GigId, WorkerId = pedro.UserId, ProposedPrice = 550, Message = "I can do it this weekend." });

        // reports and notifications
        foreach (var r in new[] { "Asked for payment outside the app", "Did not show up, kept the deposit", "Rude messages to client" })
            c.Insert(new UserReport { ReportedUserId = mark.UserId, ReporterId = ben.UserId, Reason = r, At = Ago(2) });

        c.Insert(new Notification { UserId = maria.UserId, Title = "Welcome to Local Gig!", Body = "Post your first gig with the + button.", Link = "//client/post", IsRead = true, At = Ago(30) });
        c.Insert(new Notification { UserId = juan.UserId, Title = "New gig near you", Body = "Replace bathroom faucet · ₱650.00", Link = $"gigdetails?gigId={bathroom.GigId}", At = now.AddHours(-1) });
    });
}
