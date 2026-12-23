using AutoWorkshop.Application.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Infrastructure.Persistence;

/// <summary>Hands Application its DbContext interface from EF Core's own factory.</summary>
public sealed class RequestDbContextFactory : IAutoWorkshopDbContextFactory
{
    private readonly IDbContextFactory<AutoWorkshopDbContext> _dbContextFactory;

    public RequestDbContextFactory(IDbContextFactory<AutoWorkshopDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<IAutoWorkshopDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
        await _dbContextFactory.CreateDbContextAsync(cancellationToken);
}
