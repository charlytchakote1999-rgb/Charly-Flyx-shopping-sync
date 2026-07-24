using Microsoft.EntityFrameworkCore;
using StoreService.Application;
using StoreService.Domain.Entities;

namespace StoreService.Infrastructure.Persistence;

public sealed class ProcessedTransactionRepository : IProcessedTransactionRepository
{
    private readonly StoreDbContext _db;

    public ProcessedTransactionRepository(StoreDbContext db) => _db = db;

    public Task<bool> IsProcessedAsync(string transactionId, CancellationToken ct) =>
        _db.ProcessedTransactions.AnyAsync(x => x.TransactionId == transactionId, ct);

    public async Task MarkProcessedAsync(int storeId, string transactionId, CancellationToken ct)
    {
        _db.ProcessedTransactions.Add(new ProcessedTransaction
        {
            StoreId = storeId,
            TransactionId = transactionId,
            ProcessedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }
}
