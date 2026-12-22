using InventoryService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Application.Persistence;

public interface IInventoryServiceDbContext
{
    DbSet<Warehouse> Warehouses { get; }
    DbSet<StockItem> StockItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
