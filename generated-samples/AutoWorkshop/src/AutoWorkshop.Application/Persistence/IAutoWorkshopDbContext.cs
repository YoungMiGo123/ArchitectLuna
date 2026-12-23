using AutoWorkshop.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Persistence;

public interface IAutoWorkshopDbContext : IAsyncDisposable
{
    DbSet<Customer> Customers { get; }
    DbSet<Technician> Technicians { get; }
    DbSet<Part> Parts { get; }
    DbSet<ServiceJob> ServiceJobs { get; }
    DbSet<JobPart> JobParts { get; }
    DbSet<Vehicle> Vehicles { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
