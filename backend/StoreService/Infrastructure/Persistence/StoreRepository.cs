using Microsoft.EntityFrameworkCore;
using StoreService.Application;
using StoreService.Domain.Entities;

namespace StoreService.Infrastructure.Persistence;

public sealed class StoreRepository : IStoreRepository
{
    private readonly StoreDbContext _db;

    public StoreRepository(StoreDbContext db) => _db = db;

    public async Task<Store> AddAsync(Store store, CancellationToken ct)
    {
        _db.Stores.Add(store);
        await _db.SaveChangesAsync(ct);
        return store;
    }

    public Task<Store?> GetByIdAsync(int id, CancellationToken ct) =>
        _db.Stores.FirstOrDefaultAsync(s => s.Id == id, ct);
}
