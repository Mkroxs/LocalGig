using LocalGig.Models;
using SQLite;

namespace LocalGig.Data;

/// <summary>
/// The app's SQLite database (a file in the app's private data folder). Creates the tables on first
/// use and fills them with demo data, so the app is never empty on a fresh install.
/// </summary>
public class AppDatabase
{
    public const string FileName = "localgig.db3";
    public static string DbPath => Path.Combine(FileSystem.AppDataDirectory, FileName);

    private const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    /// <summary>The open connection (tables created and seeded).</summary>
    public async Task<SQLiteAsyncConnection> GetAsync()
    {
        if (_db is not null) return _db;
        await _initLock.WaitAsync();
        try
        {
            if (_db is not null) return _db;
            var db = new SQLiteAsyncConnection(DbPath, Flags);
            await db.EnableWriteAheadLoggingAsync();
            await db.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await db.CreateTablesAsync(CreateFlags.None,
                typeof(User), typeof(WorkerProfile), typeof(Category), typeof(Gig), typeof(GigApplication),
                typeof(GigTransaction), typeof(TransactionLog), typeof(Wallet), typeof(WalletEntry));
            await db.CreateTablesAsync(CreateFlags.None, typeof(Review), typeof(Notification), typeof(UserReport));
            if (await db.Table<User>().CountAsync() == 0)
                await Seed.RunAsync(db);
            _db = db;
            return db;
        }
        finally { _initLock.Release(); }
    }

    /// <summary>Runs <paramref name="work"/> inside one SQL transaction: every change is saved, or none is (ROLLBACK on any error).</summary>
    public async Task RunInTransactionAsync(Action<SQLiteConnection> work)
    {
        var db = await GetAsync();
        await db.RunInTransactionAsync(work);
    }

    /// <summary>Deletes the database file and starts again with fresh demo data.</summary>
    public async Task ResetAsync()
    {
        if (_db is not null) { await _db.CloseAsync(); _db = null; }
        if (File.Exists(DbPath)) File.Delete(DbPath);
        await GetAsync();
    }
}
