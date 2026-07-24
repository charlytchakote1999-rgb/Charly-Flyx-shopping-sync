namespace StoreService.Application;

public sealed class StoreProcessingService
{
    // Repositories pour les donnees locales, Insights pour communiquer avec le Client.
    private readonly IStoreRepository _storeRepository;
    private readonly IProcessedTransactionRepository _processedRepository;
    private readonly IInsightsReader _insightsReader;
    private readonly IInsightsEventWriter _eventWriter;
    private readonly Random _random = new();

    public StoreProcessingService(
        IStoreRepository storeRepository,
        IProcessedTransactionRepository processedRepository,
        IInsightsReader insightsReader,
        IInsightsEventWriter eventWriter)
    {
        _storeRepository = storeRepository;
        _processedRepository = processedRepository;
        _insightsReader = insightsReader;
        _eventWriter = eventWriter;
    }

    // Verifie le nom puis cree un magasin local.
    public async Task<Domain.Entities.Store> CreateStoreAsync(string name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Store name is required.");
        }

        return await _storeRepository.AddAsync(new Domain.Entities.Store { Name = name.Trim() }, ct);
    }

    // Retourne seulement les soumissions Azure qui n'ont pas deja ete traitees localement.
    public async Task<IReadOnlyList<ListSubmittedEvent>> GetPendingTransactionsAsync(int storeId, CancellationToken ct)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, ct);
        if (store is null)
        {
            throw new InvalidOperationException("Store not found.");
        }

        var submitted = await _insightsReader.GetSubmittedEventsByStoreIdAsync(storeId, ct);
        var pending = new List<ListSubmittedEvent>();

        foreach (var tx in submitted)
        {
            if (!await _processedRepository.IsProcessedAsync(tx.TransactionId, ct))
            {
                pending.Add(tx);
            }
        }

        return pending;
    }

    // Traite une transaction une seule fois et publie le resultat destine au Client.
    public async Task<ListProcessedEvent> ProcessTransactionAsync(int storeId, string transactionId, CancellationToken ct)
    {
        var store = await _storeRepository.GetByIdAsync(storeId, ct);
        if (store is null)
        {
            throw new InvalidOperationException("Store not found.");
        }

        if (await _processedRepository.IsProcessedAsync(transactionId, ct))
        {
            throw new InvalidOperationException("Transaction already processed.");
        }

        var submission = await _insightsReader.GetSubmittedEventByTransactionIdAsync(transactionId, ct);
        if (submission is null)
        {
            throw new InvalidOperationException("Transaction not found in Application Insights.");
        }

        if (submission.StoreId != storeId)
        {
            throw new InvalidOperationException("Transaction does not belong to this store.");
        }

        var bought = SelectRandomSubset(submission.Products);
        var processed = new ListProcessedEvent(submission.TransactionId, submission.ListId, storeId, bought);

        // Ecrit le resultat dans Azure puis garde une trace locale pour eviter un doublon.
        await _eventWriter.TrackListProcessedAsync(processed, ct);
        await _processedRepository.MarkProcessedAsync(storeId, transactionId, ct);

        return processed;
    }

    // Simule la disponibilite : chaque produit a 60 % de chance d'etre achete.
    private IReadOnlyList<string> SelectRandomSubset(IReadOnlyList<string> products)
    {
        if (products.Count == 0)
        {
            return Array.Empty<string>();
        }

        var selected = products.Where(_ => _random.NextDouble() >= 0.4).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return selected;
    }
}
