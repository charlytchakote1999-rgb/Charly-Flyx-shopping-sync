namespace StoreService.Domain.Entities;

public sealed class Store
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class ProcessedTransaction
{
    public int Id { get; set; }
    public int StoreId { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}