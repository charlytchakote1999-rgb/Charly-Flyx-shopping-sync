using ClientService.Application;
using ClientService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClientService.Infrastructure.Persistence;

public sealed class ShoppingListRepository : IShoppingListRepository
{
    private readonly ClientDbContext _db;

    public ShoppingListRepository(ClientDbContext db) => _db = db;

    public async Task<ShoppingList> AddAsync(ShoppingList list, CancellationToken ct)
    {
        _db.ShoppingLists.Add(list);
        await _db.SaveChangesAsync(ct);
        return list;
    }

    public Task<ShoppingList?> GetByIdAsync(int id, CancellationToken ct) =>
        _db.ShoppingLists.Include(l => l.Items).FirstOrDefaultAsync(l => l.Id == id, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
