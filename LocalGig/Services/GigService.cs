using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public class GigService(AppDatabase database, NotificationService notes)
{
    public async Task<List<Category>> GetCategoriesAsync()
    {
        var db = await database.GetAsync();
        var cats = await db.Table<Category>().ToListAsync();
        return cats.OrderBy(c => c.Name == "Other").ThenBy(c => c.Name).ToList();
    }

    public static string? Validate(Gig g)
    {
        if (string.IsNullOrWhiteSpace(g.Title) || g.Title.Trim().Length < 5) return "Title must be at least 5 characters.";
        if (g.CategoryId == 0) return "Please pick a category.";
        if (g.Budget < 50) return "Budget must be at least ₱50.";
        if (g.Budget > 1_000_000) return "Budget is too large.";
        if (string.IsNullOrWhiteSpace(g.Location)) return "Please enter the location.";
        if (string.IsNullOrWhiteSpace(g.Barangay)) return "Please enter the barangay.";
        if (g.ScheduleDate < DateTime.Now.AddMinutes(-5)) return "Schedule must be in the future.";
        return null;
    }

    public async Task<string?> SaveGigAsync(Gig gig)
    {
        var error = Validate(gig);
        if (error is not null) return error;
        var db = await database.GetAsync();
        gig.Title = gig.Title.Trim();
        if (gig.GigId == 0) await db.InsertAsync(gig);
        else
        {
            var current = await db.FindAsync<Gig>(gig.GigId);
            if (current is null || current.Status != GigStatus.Open) return "Only Open gigs can be edited.";
            await db.UpdateAsync(gig);
        }
        return null;
    }

    public async Task<string?> DeleteGigAsync(int gigId, int clientId)
    {
        var db = await database.GetAsync();
        var gig = await db.FindAsync<Gig>(gigId);
        if (gig is null || gig.ClientId != clientId) return "Gig not found.";
        if (gig.Status != GigStatus.Open) return "Only Open gigs can be deleted.";
        await database.RunInTransactionAsync(c =>
        {
            c.Execute("DELETE FROM Applications WHERE GigId = ?", gigId);
            c.Execute("DELETE FROM GigMedia WHERE GigId = ?", gigId);
            c.Delete<Gig>(gigId);
        });
        return null;
    }

    // media
    public const int MaxMedia = 6;
    public const long MaxVideoBytes = 50L * 1024 * 1024;

    public async Task<List<GigMedia>> GetMediaAsync(int gigId) =>
        await (await database.GetAsync()).Table<GigMedia>().Where(m => m.GigId == gigId).OrderBy(m => m.SortOrder).ToListAsync();

    public async Task<string?> SetMediaAsync(int gigId, IList<GigMedia> media)
    {
        if (media.Count > MaxMedia) return $"You can add up to {MaxMedia} photos and videos.";
        await database.RunInTransactionAsync(c =>
        {
            c.Execute("DELETE FROM GigMedia WHERE GigId = ?", gigId);
            for (int i = 0; i < media.Count; i++)
                c.Insert(new GigMedia { GigId = gigId, Path = media[i].Path, IsVideo = media[i].IsVideo, SortOrder = i });
        });
        return null;
    }

    public async Task<Gig?> GetGigAsync(int gigId) => await (await database.GetAsync()).FindAsync<Gig>(gigId);

    private async Task<List<GigItem>> ToItemsAsync(List<Gig> gigs, int? workerId = null)
    {
        var db = await database.GetAsync();
        var cats = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.CategoryId, c => c.Name);
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var apps = await db.Table<GigApplication>().ToListAsync();
        var items = new List<GigItem>();
        foreach (var g in gigs)
            items.Add(new GigItem
            {
                Gig = g,
                CategoryName = cats.GetValueOrDefault(g.CategoryId, "Other"),
                ClientName = users.TryGetValue(g.ClientId, out var u) ? u.FullName : "Unknown",
                ClientPhoto = u?.PhotoPath ?? "",
                ClientRating = await GetRatingAsync(g.ClientId),
                ApplicantCount = apps.Count(a => a.GigId == g.GigId),
                AlreadyApplied = workerId.HasValue && apps.Any(a => a.GigId == g.GigId && a.WorkerId == workerId),
            });
        return items;
    }

    public async Task<List<GigItem>> GetClientGigsAsync(int clientId, string? status)
    {
        var db = await database.GetAsync();
        var q = db.Table<Gig>().Where(g => g.ClientId == clientId && g.Status != GigStatus.Removed);
        if (!string.IsNullOrEmpty(status) && status != "All") q = q.Where(g => g.Status == status);
        return await ToItemsAsync(await q.OrderByDescending(g => g.CreatedAt).ToListAsync());
    }

    public async Task<GigItem?> GetGigItemAsync(int gigId, int? workerId = null)
    {
        var g = await GetGigAsync(gigId);
        return g is null ? null : (await ToItemsAsync([g], workerId)).First();
    }

    public async Task<List<GigItem>> SearchOpenGigsAsync(int workerId, string? keyword, int? categoryId, string? barangay, decimal? minBudget, decimal? maxBudget)
    {
        var db = await database.GetAsync();
        var list = await db.Table<Gig>().Where(g => g.Status == GigStatus.Open).OrderBy(g => g.ScheduleDate).ToListAsync();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            list = list.Where(g => g.Title.Contains(k, StringComparison.OrdinalIgnoreCase) || g.Description.Contains(k, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (categoryId is > 0) list = list.Where(g => g.CategoryId == categoryId).ToList();
        if (!string.IsNullOrWhiteSpace(barangay)) list = list.Where(g => g.Barangay.Contains(barangay.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (minBudget.HasValue) list = list.Where(g => g.Budget >= minBudget).ToList();
        if (maxBudget.HasValue) list = list.Where(g => g.Budget <= maxBudget).ToList();
        return await ToItemsAsync(list, workerId);
    }

    public async Task<List<GigItem>> GetAllGigsAsync()
    {
        var db = await database.GetAsync();
        var list = await db.Table<Gig>().Where(g => g.Status != GigStatus.Removed).ToListAsync();
        list = list.OrderByDescending(g => g.ReportCount).ThenByDescending(g => g.CreatedAt).ToList();
        return await ToItemsAsync(list);
    }

    public async Task<string?> ApplyAsync(int gigId, int workerId, decimal price, string message)
    {
        var db = await database.GetAsync();
        var gig = await db.FindAsync<Gig>(gigId);
        if (gig is null || gig.Status != GigStatus.Open) return "This gig is no longer open.";
        if (gig.ClientId == workerId) return "You can't apply to your own gig.";
        if (price < 50) return "Proposed price must be at least ₱50.";
        if (price > 1_000_000) return "Proposed price is too high.";
        if (await db.Table<GigApplication>().Where(a => a.GigId == gigId && a.WorkerId == workerId).CountAsync() > 0)
            return "You already applied to this gig.";
        var worker = await db.FindAsync<User>(workerId);
        await db.InsertAsync(new GigApplication { GigId = gigId, WorkerId = workerId, ProposedPrice = price, Message = message.Trim() });
        await notes.AddAsync(gig.ClientId, "New applicant", $"{worker?.FullName} applied to \"{gig.Title}\" for {Fmt.Peso(price)}.", $"applicants?gigId={gig.GigId}");
        return null;
    }

    public async Task<List<ApplicationItem>> GetApplicantsAsync(int gigId)
    {
        var db = await database.GetAsync();
        var apps = await db.Table<GigApplication>().Where(a => a.GigId == gigId).OrderBy(a => a.AppliedAt).ToListAsync();
        return await ToAppItemsAsync(apps);
    }

    public async Task<List<ApplicationItem>> GetWorkerApplicationsAsync(int workerId, string? status)
    {
        var db = await database.GetAsync();
        var q = db.Table<GigApplication>().Where(a => a.WorkerId == workerId);
        if (!string.IsNullOrEmpty(status) && status != "All") q = q.Where(a => a.Status == status);
        return await ToAppItemsAsync(await q.OrderByDescending(a => a.AppliedAt).ToListAsync());
    }

    private async Task<List<ApplicationItem>> ToAppItemsAsync(List<GigApplication> apps)
    {
        var db = await database.GetAsync();
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var gigs = (await db.Table<Gig>().ToListAsync()).ToDictionary(g => g.GigId);
        var profiles = (await db.Table<WorkerProfile>().ToListAsync()).ToDictionary(p => p.WorkerId);
        var result = new List<ApplicationItem>();
        foreach (var a in apps)
        {
            var g = gigs.GetValueOrDefault(a.GigId);
            var w = users.GetValueOrDefault(a.WorkerId);
            result.Add(new ApplicationItem
            {
                App = a,
                GigTitle = g?.Title ?? "",
                ClientName = g is not null && users.TryGetValue(g.ClientId, out var c) ? c.FullName : "",
                WorkerName = w?.FullName ?? "",
                WorkerInitials = w?.Initials ?? "",
                WorkerPhoto = w?.PhotoPath ?? "",
                WorkerSkills = profiles.TryGetValue(a.WorkerId, out var p) ? string.Join(" · ", p.Skills.Split(",", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) : "",
                WorkerRating = await GetRatingAsync(a.WorkerId),
                WorkerJobs = await db.Table<GigTransaction>().Where(t => t.WorkerId == a.WorkerId && t.Status == TxStatus.Completed).CountAsync(),
            });
        }
        return result;
    }

    public async Task<string?> RejectApplicationAsync(int applicationId)
    {
        var db = await database.GetAsync();
        var app = await db.FindAsync<GigApplication>(applicationId);
        if (app is null || app.Status != AppStatus.Pending) return "This application can no longer be changed.";
        app.Status = AppStatus.Rejected;
        await db.UpdateAsync(app);
        var gig = await db.FindAsync<Gig>(app.GigId);
        await notes.AddAsync(app.WorkerId, "Application not selected", $"Your application for \"{gig?.Title}\" was not accepted.", "//worker/applications");
        return null;
    }

    public async Task<WorkerProfile> GetProfileAsync(int workerId)
    {
        var db = await database.GetAsync();
        return await db.FindAsync<WorkerProfile>(workerId) ?? new WorkerProfile { WorkerId = workerId };
    }

    public async Task<string?> SaveProfileAsync(WorkerProfile p)
    {
        if (p.HourlyRate < 0) return "Rate can't be negative.";
        if (p.HourlyRate > 100_000) return "Hourly rate is too high.";
        p.Skills = string.Join(",", (p.Skills ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase));
        if (p.Skills.Length == 0) return "Add at least one skill.";
        var db = await database.GetAsync();
        await db.InsertOrReplaceAsync(p);
        return null;
    }

    public async Task<double> GetRatingAsync(int userId)
    {
        var db = await database.GetAsync();
        var r = await db.Table<Review>().Where(x => x.RevieweeId == userId).ToListAsync();
        return r.Count == 0 ? 0 : Math.Round(r.Average(x => x.Rating), 1);
    }

    public async Task<int> GetReviewCountAsync(int userId) => await (await database.GetAsync()).Table<Review>().Where(x => x.RevieweeId == userId).CountAsync();

    public async Task<List<ReviewItem>> GetReviewsAsync(int userId)
    {
        var db = await database.GetAsync();
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var list = await db.Table<Review>().Where(x => x.RevieweeId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync();
        return list.Select(r => new ReviewItem
        {
            ReviewerName = users.GetValueOrDefault(r.ReviewerId)?.FullName ?? "",
            ReviewerInitials = users.GetValueOrDefault(r.ReviewerId)?.Initials ?? "",
            ReviewerPhoto = users.GetValueOrDefault(r.ReviewerId)?.PhotoPath ?? "",
            Rating = r.Rating, Comment = r.Comment, At = r.CreatedAt,
        }).ToList();
    }

    public async Task<bool> HasReviewedAsync(int transactionId, int reviewerId) =>
        await (await database.GetAsync()).Table<Review>().Where(r => r.TransactionId == transactionId && r.ReviewerId == reviewerId).CountAsync() > 0;

    public async Task<string?> AddReviewAsync(int transactionId, int reviewerId, int rating, string comment)
    {
        if (rating is < 1 or > 5) return "Please choose 1 to 5 stars.";
        var db = await database.GetAsync();
        var tx = await db.FindAsync<GigTransaction>(transactionId);
        if (tx is null || tx.Status != TxStatus.Completed) return "You can only rate completed jobs.";
        if (await HasReviewedAsync(transactionId, reviewerId)) return "You already rated this job.";
        var reviewee = reviewerId == tx.ClientId ? tx.WorkerId : tx.ClientId;
        await db.InsertAsync(new Review { TransactionId = transactionId, ReviewerId = reviewerId, RevieweeId = reviewee, Rating = rating, Comment = comment.Trim() });
        var reviewer = await db.FindAsync<User>(reviewerId);
        await notes.AddAsync(reviewee, $"New {rating}-star review", $"{reviewer?.FullName}: \"{comment.Trim()}\"");
        return null;
    }
}
