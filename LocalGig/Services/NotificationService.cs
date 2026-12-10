using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public class NotificationService(AppDatabase database)
{
    public async Task AddAsync(int userId, string title, string body, string? link = null)
    {
        var db = await database.GetAsync();
        await db.InsertAsync(new Notification { UserId = userId, Title = title, Body = body, Link = link });
    }

    public async Task<List<Notification>> GetAsync(int userId)
    {
        var db = await database.GetAsync();
        return await db.Table<Notification>().Where(n => n.UserId == userId).OrderByDescending(n => n.At).Take(50).ToListAsync();
    }

    public async Task<int> UnreadCountAsync(int userId) =>
        await (await database.GetAsync()).Table<Notification>().Where(n => n.UserId == userId && !n.IsRead).CountAsync();

    public async Task MarkAllReadAsync(int userId) =>
        await (await database.GetAsync()).ExecuteAsync("UPDATE Notifications SET IsRead = 1 WHERE UserId = ?", userId);
}
