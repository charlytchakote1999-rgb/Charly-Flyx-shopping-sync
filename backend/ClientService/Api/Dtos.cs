using ClientService.Domain.Entities;

namespace ClientService.Api;

public sealed record CreateClientRequest(string Name);
public sealed record CreateShoppingListRequest(int ClientId, string Name, IReadOnlyList<string> Products);
public sealed record UpdateShoppingListRequest(string Name, IReadOnlyList<string> Products);
public sealed record SubmitShoppingListRequest(int StoreId);

public sealed record ShoppingListResponse(
    int Id,
    int ClientId,
    string Name,
    string Status,
    string? LastTransactionId,
    IReadOnlyList<string> Products)
{
    public static ShoppingListResponse FromEntity(ShoppingList list) => new(
        list.Id,
        list.ClientId,
        list.Name,
        list.Status.ToString(),
        list.LastTransactionId,
        list.Items.Select(i => i.ProductName).ToList());
}
