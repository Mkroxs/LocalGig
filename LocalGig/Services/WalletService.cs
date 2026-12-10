using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public class WalletService(AppDatabase database)
{
    public const decimal MinCashIn = 100, MaxCashIn = 50_000;

    public async Task<decimal> GetBalanceAsync(int userId)
    {
        var db = await database.GetAsync();
        return (await db.FindAsync<Wallet>(userId))?.Balance ?? 0;
    }

    public async Task<string?> CashInAsync(int userId, decimal amount, string source = "GCash")
    {
        if (amount < MinCashIn) return $"Minimum cash in is {Fmt.Peso(MinCashIn)}.";
        if (amount > MaxCashIn) return $"Maximum cash in is {Fmt.Peso(MaxCashIn)}.";
        await database.RunInTransactionAsync(c =>
        {
            var w = c.Find<Wallet>(userId) ?? new Wallet { UserId = userId };
            w.Balance += amount;
            c.InsertOrReplace(w);
            c.Insert(new WalletEntry { UserId = userId, Amount = amount, Type = "CashIn", Description = $"Cash in · {source}" });
            var role = c.Find<User>(userId)?.Role;
            c.Insert(new Notification { UserId = userId, Title = "Cash in successful", Body = $"{Fmt.Peso(amount)} was added to your wallet.", Link = role == Roles.Client ? "//client/wallet" : role == Roles.Worker ? "//worker/earnings" : null });
        });
        return null;
    }

    public async Task<List<LedgerItem>> GetLedgerAsync(int userId)
    {
        var db = await database.GetAsync();
        var list = await db.Table<WalletEntry>().Where(e => e.UserId == userId).OrderByDescending(e => e.At).Take(100).ToListAsync();
        return list.Select(e => new LedgerItem { Entry = e }).ToList();
    }

    public async Task<decimal> TotalEarnedAsync(int workerId)
    {
        var db = await database.GetAsync();
        var list = await db.Table<WalletEntry>().Where(e => e.UserId == workerId && e.Type == "Earning").ToListAsync();
        var cash = await db.Table<GigTransaction>().Where(t => t.WorkerId == workerId && t.Status == TxStatus.Completed && t.PaymentMethod == PayMethod.Cash).ToListAsync();
        return list.Sum(e => e.Amount) + cash.Sum(t => t.WorkerNet);
    }
}
