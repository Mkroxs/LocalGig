using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public record DashboardStats(int Users, int Clients, int Workers, int OpenGigs, int GigsToday, int Completed, decimal Fees, int Disputes, int[] Week);

/// <summary>Admin: dashboard totals, users (block/unblock), gigs, categories and reports.</summary>
public class AdminService(AppDatabase database, NotificationService notes)
{
    public async Task<DashboardStats> GetStatsAsync()
    {
        var db = await database.GetAsync();
        var users = await db.Table<User>().ToListAsync();
        var gigs = await db.Table<Gig>().ToListAsync();
        var txs = await db.Table<GigTransaction>().ToListAsync();
        var week = new int[7];
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        foreach (var t in txs) { var d = (t.CreatedAt.Date - monday).Days; if (d is >= 0 and < 7) week[d]++; }
        return new DashboardStats(
            users.Count(u => u.Role != Roles.Admin), users.Count(u => u.Role == Roles.Client), users.Count(u => u.Role == Roles.Worker),
            gigs.Count(g => g.Status == GigStatus.Open), gigs.Count(g => g.CreatedAt.Date == DateTime.Today),
            txs.Count(t => t.Status == TxStatus.Completed), txs.Where(t => t.Status == TxStatus.Completed).Sum(t => t.ServiceFee),
            txs.Count(t => t.IsDisputed && t.Status != TxStatus.Completed && t.Status != TxStatus.Cancelled), week);
    }

    // ---------- users ----------
    public async Task<List<UserItem>> GetUsersAsync(string? search, string? role)
    {
        var db = await database.GetAsync();
        var users = await db.Table<User>().OrderBy(u => u.FullName).ToListAsync();
        var reports = await db.Table<UserReport>().ToListAsync();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            users = users.Where(u => u.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) || u.Email.Contains(s, StringComparison.OrdinalIgnoreCase) || u.Role.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrEmpty(role) && role != "All") users = users.Where(u => u.Role == role).ToList();
        return users.Select(u => new UserItem { User = u, ReportCount = reports.Count(r => r.ReportedUserId == u.UserId) })
            .OrderByDescending(i => i.ReportCount).ThenBy(i => i.Name).ToList();
    }

    public async Task<List<UserReport>> GetReportsForAsync(int userId) =>
        await (await database.GetAsync()).Table<UserReport>().Where(r => r.ReportedUserId == userId).OrderByDescending(r => r.At).ToListAsync();

    public async Task<string?> SetBlockedAsync(int userId, bool blocked)
    {
        var db = await database.GetAsync();
        var u = await db.FindAsync<User>(userId);
        if (u is null) return "User not found.";
        if (u.Role == Roles.Admin) return "Admins can't be blocked.";
        u.IsBlocked = blocked;
        await db.UpdateAsync(u);
        if (!blocked) await notes.AddAsync(userId, "Account restored", "Your account was unblocked. You can sign in again.");
        return null;
    }

    // ---------- gigs ----------
    public async Task<string?> RemoveGigAsync(int gigId)
    {
        var db = await database.GetAsync();
        var g = await db.FindAsync<Gig>(gigId);
        if (g is null) return "Gig not found.";
        if (g.Status is not (GigStatus.Open)) return "Only Open gigs can be removed (others have a transaction).";
        await database.RunInTransactionAsync(c =>
        {
            g.Status = GigStatus.Removed; c.Update(g);
            c.Execute("UPDATE Applications SET Status = ? WHERE GigId = ? AND Status = ?", AppStatus.Rejected, gigId, AppStatus.Pending);
            c.Insert(new Notification { UserId = g.ClientId, Title = "Gig removed", Body = $"\"{g.Title}\" was removed for breaking the community rules." });
        });
        return null;
    }

    // ---------- categories ----------
    public async Task<List<CategoryItem>> GetCategoryItemsAsync()
    {
        var db = await database.GetAsync();
        var cats = await db.Table<Category>().OrderBy(c => c.Name).ToListAsync();
        var gigs = await db.Table<Gig>().Where(g => g.Status != GigStatus.Removed).ToListAsync();
        return cats.Select(c => new CategoryItem { Category = c, GigCount = gigs.Count(g => g.CategoryId == c.CategoryId) }).ToList();
    }

    public async Task<string?> SaveCategoryAsync(int id, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length < 3) return "Category name must be at least 3 characters.";
        var db = await database.GetAsync();
        var dup = await db.Table<Category>().Where(c => c.Name == name && c.CategoryId != id).CountAsync();
        if (dup > 0) return "That category already exists.";
        if (id == 0) await db.InsertAsync(new Category { Name = name });
        else await db.UpdateAsync(new Category { CategoryId = id, Name = name });
        return null;
    }

    public async Task<string?> DeleteCategoryAsync(int id)
    {
        var db = await database.GetAsync();
        if (await db.Table<Gig>().Where(g => g.CategoryId == id).CountAsync() > 0) return "This category is used by gigs. Rename it instead.";
        await db.DeleteAsync<Category>(id);
        return null;
    }

    // ---------- reports ----------
    public async Task<(decimal revenue, int count, decimal volume, List<BarItem> weeks, List<BarItem> categories, List<TopWorkerItem> top)> GetReportAsync(DateTime from, DateTime to)
    {
        var db = await database.GetAsync();
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var gigs = (await db.Table<Gig>().ToListAsync()).ToDictionary(g => g.GigId);
        var cats = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.CategoryId, c => c.Name);
        var done = (await db.Table<GigTransaction>().Where(t => t.Status == TxStatus.Completed).ToListAsync())
            .Where(t => t.CompletedAt.HasValue && t.CompletedAt.Value.Date >= from.Date && t.CompletedAt.Value.Date <= to.Date).ToList();

        // revenue per week of the range
        var weeks = new List<BarItem>();
        for (var s = from.Date; s <= to.Date; s = s.AddDays(7))
        {
            var e = s.AddDays(6) > to.Date ? to.Date : s.AddDays(6);
            var fee = done.Where(t => t.CompletedAt!.Value.Date >= s && t.CompletedAt!.Value.Date <= e).Sum(t => t.ServiceFee);
            weeks.Add(new BarItem { Label = $"{s:MMM d}–{e:d}", ValueText = Fmt.Peso(fee), Fraction = (double)fee });
        }
        var maxW = weeks.Count == 0 ? 1 : Math.Max(1, weeks.Max(w => w.Fraction));
        weeks.ForEach(w => w.Fraction /= maxW);

        // transactions by category
        var palette = new[] { "#0E7C66", "#2563EB", "#F59E0B", "#7C3AED", "#DB2777", "#0891B2", "#94A3B8" };
        var byCat = done.GroupBy(t => gigs.TryGetValue(t.GigId, out var g) ? cats.GetValueOrDefault(g.CategoryId, "Other") : "Other")
            .Select(gr => (name: gr.Key, n: gr.Count())).OrderByDescending(x => x.n).ToList();
        var total = Math.Max(1, done.Count);
        var categories = byCat.Select((x, i) => new BarItem
        {
            Label = x.name, ValueText = $"{x.n} · {100.0 * x.n / total:0}%", Fraction = (double)x.n / Math.Max(1, byCat.Max(y => y.n)),
            BarColor = Color.FromArgb(palette[i % palette.Length]),
        }).ToList();

        // top workers by earnings
        var top = done.GroupBy(t => t.WorkerId).Select(gr => (id: gr.Key, net: gr.Sum(t => t.WorkerNet), jobs: gr.Count()))
            .OrderByDescending(x => x.net).Take(5).Select((x, i) => new TopWorkerItem
            {
                Rank = i + 1, Name = users.GetValueOrDefault(x.id)?.FullName ?? "", Initials = users.GetValueOrDefault(x.id)?.Initials ?? "",
                Sub = $"{x.jobs} jobs", EarnedText = Fmt.Peso(x.net),
            }).ToList();

        return (done.Sum(t => t.ServiceFee), done.Count, done.Sum(t => t.Amount), weeks, categories, top);
    }
}
