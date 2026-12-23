using AutoWorkshop.Application.Common.Abstractions;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Common;
using AutoWorkshop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AutoWorkshop.Infrastructure;

public sealed class AutoWorkshopDbContext : DbContext, IAutoWorkshopDbContext
{
    private readonly IUserContext _userContext;
    private readonly IDateTimeProvider _clock;

    /// <summary>Created through the DbContext factory, which always supplies the current request's context.</summary>
    public AutoWorkshopDbContext(DbContextOptions<AutoWorkshopDbContext> options, IUserContext userContext, IDateTimeProvider clock)
        : base(options)
    {
        _userContext = userContext;
        _clock = clock;
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<ServiceJob> ServiceJobs => Set<ServiceJob>();
    public DbSet<JobPart> JobParts => Set<JobPart>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AutoWorkshopDbContext).Assembly);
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
