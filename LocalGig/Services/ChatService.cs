using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public class ChatService(AppDatabase database)
{
    public const int MaxLength = 500;

    public async Task<string?> SendAsync(int txId, int senderId, string text)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return "Type a message first.";
        if (text.Length > MaxLength) return $"Messages can be up to {MaxLength} characters.";
        var db = await database.GetAsync();
        var t = await db.FindAsync<GigTransaction>(txId);
        if (t is null) return "This job no longer exists.";
        if (senderId != t.ClientId && senderId != t.WorkerId) return "Only the client and the hired worker can chat here.";
        if (t.Status == TxStatus.Cancelled) return "This job was cancelled, so the chat is closed.";
        await db.InsertAsync(new ChatMessage { TransactionId = txId, SenderId = senderId, ReceiverId = senderId == t.ClientId ? t.WorkerId : t.ClientId, Text = text });
        return null;
    }

    public async Task<List<MessageItem>> GetMessagesAsync(int txId, int meId)
    {
        var db = await database.GetAsync();
        var list = await db.Table<ChatMessage>().Where(m => m.TransactionId == txId).OrderBy(m => m.At).ToListAsync();
        return list.Select(m => new MessageItem { Text = m.Text, IsMine = m.SenderId == meId, At = m.At }).ToList();
    }

    public async Task MarkReadAsync(int txId, int meId) =>
        await (await database.GetAsync()).ExecuteAsync("UPDATE Messages SET IsRead = 1 WHERE TransactionId = ? AND ReceiverId = ?", txId, meId);

    public async Task<int> UnreadCountAsync(int meId) =>
        await (await database.GetAsync()).Table<ChatMessage>().Where(m => m.ReceiverId == meId && !m.IsRead).CountAsync();

    public async Task<List<ChatThreadItem>> GetThreadsAsync(int meId)
    {
        var db = await database.GetAsync();
        var txs = await db.Table<GigTransaction>().Where(t => (t.ClientId == meId || t.WorkerId == meId) && t.Status != TxStatus.Cancelled).ToListAsync();
        var users = (await db.Table<User>().ToListAsync()).ToDictionary(u => u.UserId);
        var gigs = (await db.Table<Gig>().ToListAsync()).ToDictionary(g => g.GigId);
        var msgs = await db.Table<ChatMessage>().Where(m => m.SenderId == meId || m.ReceiverId == meId).ToListAsync();
        return txs.Select(t =>
        {
            var other = users.GetValueOrDefault(t.ClientId == meId ? t.WorkerId : t.ClientId);
            var mine = msgs.Where(m => m.TransactionId == t.TransactionId).OrderBy(m => m.At).ToList();
            var last = mine.LastOrDefault();
            return new ChatThreadItem
            {
                TransactionId = t.TransactionId,
                OtherName = other?.FullName ?? "", OtherInitials = other?.Initials ?? "", OtherPhoto = other?.PhotoPath ?? "",
                GigTitle = gigs.GetValueOrDefault(t.GigId)?.Title ?? "",
                LastText = last is null ? "" : (last.SenderId == meId ? "You: " : "") + last.Text,
                LastAt = last?.At ?? default,
                Unread = mine.Count(m => m.ReceiverId == meId && !m.IsRead),
            };
        })
        .Where(x => x.LastAt != default || txs.First(t => t.TransactionId == x.TransactionId).Status != TxStatus.Completed)
        .OrderByDescending(x => x.LastAt == default ? DateTime.MinValue : x.LastAt).ToList();
    }

    public async Task<(string otherName, string otherInitials, string otherPhoto, string gigTitle, string reference, bool closed)?> GetHeaderAsync(int txId, int meId)
    {
        var db = await database.GetAsync();
        var t = await db.FindAsync<GigTransaction>(txId);
        if (t is null) return null;
        var other = await db.FindAsync<User>(t.ClientId == meId ? t.WorkerId : t.ClientId);
        var gig = await db.FindAsync<Gig>(t.GigId);
        return (other?.FullName ?? "", other?.Initials ?? "", other?.PhotoPath ?? "", gig?.Title ?? "", t.ReferenceNo, t.Status == TxStatus.Cancelled);
    }
}
