using Microsoft.EntityFrameworkCore;
using StoreService.Domain.Entities;

namespace StoreService.Infrastructure.Persistence;

public sealed class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options) : base(options) { }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<ProcessedTransaction> ProcessedTransactions => Set<ProcessedTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Store>().HasKey(s => s.Id);
        modelBuilder.Entity<ProcessedTransaction>().HasKey(p => p.Id);
        modelBuilder.Entity<ProcessedTransaction>()
            .HasIndex(p => p.TransactionId)
            .IsUnique();
    }
}
