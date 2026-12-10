using LocalGig.Models;
using SQLite;

namespace LocalGig.Data;

public class AppDatabase
{
    public const string FileName = "localgig.db3";
    public const int DataVersion = 10;
    public static string DbPath => Path.Combine(FileSystem.AppDataDirectory, FileName);

    private const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    public async Task<SQLiteAsyncConnection> GetAsync()
    {
        if (_db is not null) return _db;
        await _initLock.WaitAsync();
        try
        {
            if (_db is not null) return _db;
            var db = new SQLiteAsyncConnection(DbPath, Flags);
            if (await db.ExecuteScalarAsync<int>("PRAGMA user_version") < DataVersion)
            {
                await db.CloseAsync();
                foreach (var f in new[] { DbPath, DbPath + "-wal", DbPath + "-shm" }) if (File.Exists(f)) File.Delete(f);
                db = new SQLiteAsyncConnection(DbPath, Flags);
            }
            await db.EnableWriteAheadLoggingAsync();
            await db.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await db.CreateTablesAsync(CreateFlags.None,
                typeof(User), typeof(WorkerProfile), typeof(Category), typeof(Gig), typeof(GigApplication),
                typeof(GigTransaction), typeof(TransactionLog), typeof(Wallet), typeof(WalletEntry));
            await db.CreateTablesAsync(CreateFlags.None, typeof(Review), typeof(Notification), typeof(UserReport), typeof(ChatMessage), typeof(GigMedia));
            if (await db.Table<User>().CountAsync() == 0)
                await Seed.RunAsync(db);
            await db.ExecuteAsync($"PRAGMA user_version = {DataVersion}");
            _db = db;
            return db;
        }
        finally { _initLock.Release(); }
    }

    public async Task RunInTransactionAsync(Action<SQLiteConnection> work)
    {
        var db = await GetAsync();
        await db.RunInTransactionAsync(work);
    }

    public async Task ResetAsync()
    {
        if (_db is not null) { await _db.CloseAsync(); _db = null; }
        if (File.Exists(DbPath)) File.Delete(DbPath);
        await GetAsync();
    }
}
