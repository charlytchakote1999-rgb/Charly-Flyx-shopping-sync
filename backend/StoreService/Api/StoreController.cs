using Microsoft.AspNetCore.Mvc;
using StoreService.Application;

namespace StoreService.Api;

[ApiController]
[Route("api/stores")]
public sealed class StoreController : ControllerBase
{
    private readonly StoreProcessingService _service;

    // Le controller expose les routes, tandis que le service contient la logique metier.
    public StoreController(StoreProcessingService service) => _service = service;

    // Cree un magasin dans la base Magasin.
    [HttpPost]
    public async Task<IActionResult> CreateStore([FromBody] CreateStoreRequest request, CancellationToken ct)
    {
        var store = await _service.CreateStoreAsync(request.Name, ct);
        return Ok(store);
    }

    // Lit dans Application Insights les listes soumises a ce magasin.
    [HttpGet("{storeId:int}/pending-transactions")]
    public async Task<IActionResult> GetPendingTransactions(int storeId, CancellationToken ct)
    {
        var pending = await _service.GetPendingTransactionsAsync(storeId, ct);
        var response = pending.Select(p => new SubmissionEventResponse(p.TransactionId, p.ListId, p.ClientId, p.StoreId, p.Products));
        return Ok(response);
    }

    // Simule les produits achetes et publie le resultat dans Application Insights.
    [HttpPost("{storeId:int}/process-transaction/{transactionId}")]
    public async Task<IActionResult> ProcessTransaction(int storeId, string transactionId, CancellationToken ct)
    {
        var result = await _service.ProcessTransactionAsync(storeId, transactionId, ct);
        return Ok(result);
    }
}
