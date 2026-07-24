namespace ClientService.Domain.Entities;

public sealed class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class ShoppingList
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ListStatus Status { get; set; } = ListStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? LastTransactionId { get; set; }
    public List<ShoppingListItem> Items { get; set; } = new();
}

public sealed class ShoppingListItem
{
    public int Id { get; set; }
    public int ShoppingListId { get; set; }
    public string ProductName { get; set; } = string.Empty;
}

public enum ListStatus { Draft, Submitted, Completed }