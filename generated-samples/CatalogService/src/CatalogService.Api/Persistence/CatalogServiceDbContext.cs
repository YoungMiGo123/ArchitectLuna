using CatalogService.Common.Abstractions;
using CatalogService.Persistence.Common;
using CatalogService.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CatalogService.Persistence;

public sealed class CatalogServiceDbContext : DbContext
{
    private readonly IUserContext _userContext;
    private readonly IDateTimeProvider _clock;

    /// <summary>Created through the DbContext factory, which always supplies the current request's context.</summary>
    public CatalogServiceDbContext(DbContextOptions<CatalogServiceDbContext> options, IUserContext userContext, IDateTimeProvider clock)
        : base(options)
    {
        _userContext = userContext;
        _clock = clock;
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogServiceDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcConverter>();
    }

    /// <summary>PostgreSQL stores a moment, not an offset, and Npgsql refuses any offset but UTC. The moment stays the same.</summary>
    private sealed class UtcConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
    {
        public UtcConverter()
            : base(value => value.ToUniversalTime(), value => value)
        {
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Audit fields, correlation id and soft delete for every entity that has them.</summary>
    private void StampEntities()
    {
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry is { State: EntityState.Deleted, Entity: ISoftDelete deleted })
            {
                entry.State = EntityState.Unchanged;
                deleted.IsDeleted = true;
                entry.DetectChanges();
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                EntityStamp.Apply(entry.Entity, entry.State == EntityState.Added, _clock.UtcNow, _userContext.UserId, _userContext.CorrelationId);
            }
        }
    }
}
