using ClientService.Domain.Entities;

namespace ClientService.Application;

public interface IClientRepository
{
    Task<Client> AddAsync(Client client, CancellationToken ct);
    Task<Client?> GetByIdAsync(int id, CancellationToken ct);
}

public interface IShoppingListRepository
{
    Task<ShoppingList> AddAsync(ShoppingList list, CancellationToken ct);
    Task<ShoppingList?> GetByIdAsync(int id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IInsightsEventWriter
{
    Task TrackListSubmittedAsync(ListSubmittedEvent evt, CancellationToken ct);
}

public interface IInsightsReader
{
    Task<ListProcessedEvent?> GetProcessedEventByTransactionIdAsync(string transactionId, CancellationToken ct);
}

public sealed record ListSubmittedEvent(string TransactionId, int ListId, int ClientId, int StoreId, IReadOnlyList<string> Products);
public sealed record ListProcessedEvent(string TransactionId, int ListId, int StoreId, IReadOnlyList<string> BoughtProducts, DateTime ProcessedAtUtc);
