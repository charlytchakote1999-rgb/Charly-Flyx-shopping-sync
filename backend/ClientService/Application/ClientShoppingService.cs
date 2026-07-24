using ClientService.Domain.Entities;

namespace ClientService.Application;

public sealed class ClientShoppingService
{
    // Ces dependances separent la logique metier du stockage et d'Azure.
    private readonly IClientRepository _clientRepository;
    private readonly IShoppingListRepository _listRepository;
    private readonly IInsightsEventWriter _eventWriter;
    private readonly IInsightsReader _insightsReader;

    public ClientShoppingService(
        IClientRepository clientRepository,
        IShoppingListRepository listRepository,
        IInsightsEventWriter eventWriter,
        IInsightsReader insightsReader)
    {
        _clientRepository = clientRepository;
        _listRepository = listRepository;
        _eventWriter = eventWriter;
        _insightsReader = insightsReader;
    }

    // Verifie le nom puis enregistre un nouveau client.
    public async Task<Client> CreateClientAsync(string name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Client name is required.");
        }

        var client = new Client { Name = name.Trim() };
        return await _clientRepository.AddAsync(client, ct);
    }

    // Verifie le client et les produits avant de creer sa liste brouillon.
    public async Task<ShoppingList> CreateShoppingListAsync(int clientId, string listName, IReadOnlyList<string> products, CancellationToken ct)
    {
        var client = await _clientRepository.GetByIdAsync(clientId, ct);
        if (client is null)
        {
            throw new InvalidOperationException("Client not found.");
        }

        var cleaned = CleanProducts(products);
        if (cleaned.Count == 0)
        {
            throw new InvalidOperationException("A shopping list cannot be empty.");
        }

        var list = new ShoppingList
        {
            ClientId = clientId,
            Name = listName,
            Items = cleaned.Select(p => new ShoppingListItem { ProductName = p }).ToList()
        };

        return await _listRepository.AddAsync(list, ct);
    }

    // Remplace les produits uniquement tant que la liste n'a pas ete soumise.
    public async Task<ShoppingList> UpdateDraftShoppingListAsync(int listId, string listName, IReadOnlyList<string> products, CancellationToken ct)
    {
        var list = await _listRepository.GetByIdAsync(listId, ct);
        if (list is null)
        {
            throw new InvalidOperationException("Shopping list not found.");
        }

        if (list.Status != ListStatus.Draft)
        {
            throw new InvalidOperationException("Only draft shopping lists can be modified.");
        }

        var cleaned = CleanProducts(products);
        if (cleaned.Count == 0)
        {
            throw new InvalidOperationException("A shopping list cannot be empty.");
        }

        list.Name = listName.Trim();
        list.Items.Clear();
        list.Items.AddRange(cleaned.Select(p => new ShoppingListItem { ProductName = p }));
        await _listRepository.SaveChangesAsync(ct);

        return list;
    }

    // Cree un identifiant commun puis publie la demande du client dans Application Insights.
    public async Task<string> SubmitListAsync(int listId, int storeId, CancellationToken ct)
    {
        var list = await _listRepository.GetByIdAsync(listId, ct);
        if (list is null)
        {
            throw new InvalidOperationException("Shopping list not found.");
        }

        if (list.Items.Count == 0)
        {
            throw new InvalidOperationException("Shopping list has no items.");
        }

        var transactionId = Guid.NewGuid().ToString();
        list.Status = ListStatus.Submitted;
        list.LastTransactionId = transactionId;

        // Aucun appel au service Magasin : le log est le seul moyen de communication.
        await _eventWriter.TrackListSubmittedAsync(
            new ListSubmittedEvent(
                transactionId,
                list.Id,
                list.ClientId,
                storeId,
                list.Items.Select(i => i.ProductName).ToList()),
            ct);

        await _listRepository.SaveChangesAsync(ct);
        return transactionId;
    }

    // Applique le resultat du magasin en relisant l'evenement correle par TransactionId.
    public async Task<ShoppingListUpdateResult> UpdateListFromLogsAsync(int listId, CancellationToken ct)
    {
        var list = await _listRepository.GetByIdAsync(listId, ct);
        if (list is null)
        {
            throw new InvalidOperationException("Shopping list not found.");
        }

        if (string.IsNullOrWhiteSpace(list.LastTransactionId))
        {
            throw new InvalidOperationException("List has no submitted transaction.");
        }

        var processed = await _insightsReader.GetProcessedEventByTransactionIdAsync(list.LastTransactionId, ct);
        if (processed is null)
        {
            return ShoppingListUpdateResult.TransactionPending();
        }

        var allProducts = list.Items.Select(i => i.ProductName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var bought = processed.BoughtProducts.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var remaining = allProducts.Where(p => !bought.Contains(p)).ToList();

        // Si tout est achete, la liste originale est simplement terminee.
        if (remaining.Count == 0)
        {
            list.Status = ListStatus.Completed;
            await _listRepository.SaveChangesAsync(ct);
            return ShoppingListUpdateResult.Completed();
        }

        list.Status = ListStatus.Completed;

    // Sinon, une nouvelle liste brouillon ne contient que les produits restants.
        var newList = new ShoppingList
        {
            ClientId = list.ClientId,
            Name = $"{list.Name} (Remaining)",
            Status = ListStatus.Draft,
            Items = remaining.Select(p => new ShoppingListItem { ProductName = p }).ToList()
        };

        await _listRepository.AddAsync(newList, ct);
        await _listRepository.SaveChangesAsync(ct);

        return ShoppingListUpdateResult.CreatedNewList(newList.Id, remaining);
    }

    public Task<ShoppingList?> GetListAsync(int listId, CancellationToken ct) => _listRepository.GetByIdAsync(listId, ct);

    // Supprime les produits vides, normalise les espaces et evite les doublons.
    private static List<string> CleanProducts(IReadOnlyList<string> products) =>
        products.Where(static product => !string.IsNullOrWhiteSpace(product))
            .Select(static product => product.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}

public sealed class ShoppingListUpdateResult
{
    public bool IsPending { get; init; }
    public bool IsCompleted { get; init; }
    public int? NewListId { get; init; }
    public IReadOnlyList<string> RemainingProducts { get; init; } = Array.Empty<string>();

    public static ShoppingListUpdateResult TransactionPending() => new() { IsPending = true };
    public static ShoppingListUpdateResult Completed() => new() { IsCompleted = true };
    public static ShoppingListUpdateResult CreatedNewList(int id, IReadOnlyList<string> remaining) => new() { NewListId = id, RemainingProducts = remaining };
}
