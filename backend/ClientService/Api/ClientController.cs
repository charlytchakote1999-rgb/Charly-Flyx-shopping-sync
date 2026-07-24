using ClientService.Application;
using Microsoft.AspNetCore.Mvc;

namespace ClientService.Api;

[ApiController]
[Route("api")]
public sealed class ClientController : ControllerBase
{
    private readonly ClientShoppingService _service;

    // Le controller delegue toute la logique metier au service applicatif.
    public ClientController(ClientShoppingService service) => _service = service;

    // Cree un client dans la base Client.
    [HttpPost("clients")]
    public async Task<IActionResult> CreateClient([FromBody] CreateClientRequest request, CancellationToken ct)
    {
        var client = await _service.CreateClientAsync(request.Name, ct);
        return Ok(client);
    }

    // Cree une liste brouillon avec ses produits.
    [HttpPost("shopping-lists")]
    public async Task<IActionResult> CreateList([FromBody] CreateShoppingListRequest request, CancellationToken ct)
    {
        var list = await _service.CreateShoppingListAsync(request.ClientId, request.Name, request.Products, ct);
        return Ok(ShoppingListResponse.FromEntity(list));
    }

    // Modifie seulement une liste encore au statut Draft.
    [HttpPut("shopping-lists/{listId:int}")]
    public async Task<IActionResult> UpdateList(int listId, [FromBody] UpdateShoppingListRequest request, CancellationToken ct)
    {
        var list = await _service.UpdateDraftShoppingListAsync(listId, request.Name, request.Products, ct);
        return Ok(ShoppingListResponse.FromEntity(list));
    }

    // Soumet la liste au magasin en ecrivant l'evenement ListSubmitted dans Azure.
    [HttpPost("shopping-lists/{listId:int}/submit")]
    public async Task<IActionResult> SubmitList(int listId, [FromBody] SubmitShoppingListRequest request, CancellationToken ct)
    {
        var transactionId = await _service.SubmitListAsync(listId, request.StoreId, ct);
        return Ok(new { TransactionId = transactionId });
    }

    // Lit le resultat ecrit par le magasin et met a jour la liste locale.
    [HttpPost("shopping-lists/{listId:int}/update-from-logs")]
    public async Task<IActionResult> UpdateFromLogs(int listId, CancellationToken ct)
    {
        var result = await _service.UpdateListFromLogsAsync(listId, ct);
        return Ok(result);
    }

    // Retourne une liste pour l'afficher dans le portail Client.
    [HttpGet("shopping-lists/{listId:int}")]
    public async Task<IActionResult> GetList(int listId, CancellationToken ct)
    {
        var list = await _service.GetListAsync(listId, ct);
        if (list is null) return NotFound();
        return Ok(ShoppingListResponse.FromEntity(list));
    }
}
