using StoreService.Domain.Entities;

namespace StoreService.Application;

public interface IStoreRepository
{
    Task<Store> AddAsync(Store store, CancellationToken ct);
    Task<Store?> GetByIdAsync(int id, CancellationToken ct);
}

public interface IProcessedTransactionRepository
{
    Task<bool> IsProcessedAsync(string transactionId, CancellationToken ct);
    Task MarkProcessedAsync(int storeId, string transactionId, CancellationToken ct);
}

public interface IInsightsReader
{
    Task<List<ListSubmittedEvent>> GetSubmittedEventsByStoreIdAsync(int storeId, CancellationToken ct);
    Task<ListSubmittedEvent?> GetSubmittedEventByTransactionIdAsync(string transactionId, CancellationToken ct);
}

public interface IInsightsEventWriter
{
    Task TrackListProcessedAsync(ListProcessedEvent evt, CancellationToken ct);
}

public sealed record ListSubmittedEvent(string TransactionId, int ListId, int ClientId, int StoreId, IReadOnlyList<string> Products);
public sealed record ListProcessedEvent(string TransactionId, int ListId, int StoreId, IReadOnlyList<string> BoughtProducts);
