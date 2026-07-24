using ClientService.Application;
using ClientService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClientService.Infrastructure.Persistence;

public sealed class ClientRepository : IClientRepository
{
    private readonly ClientDbContext _db;

    public ClientRepository(ClientDbContext db) => _db = db;

    public async Task<Client> AddAsync(Client client, CancellationToken ct)
    {
        _db.Clients.Add(client);
        await _db.SaveChangesAsync(ct);
        return client;
    }

    public Task<Client?> GetByIdAsync(int id, CancellationToken ct) =>
        _db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);
}
