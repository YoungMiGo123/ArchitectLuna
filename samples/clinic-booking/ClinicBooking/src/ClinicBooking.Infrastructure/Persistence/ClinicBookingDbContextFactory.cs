using ClinicBooking.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicBooking.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add`/`database update` can create a
/// ClinicBookingDbContext without the app's runtime DI container. Uses the local development
/// connection string; pass --connection to target a different database.
/// </summary>
public sealed class ClinicBookingDbContextFactory : IDesignTimeDbContextFactory<ClinicBookingDbContext>
{
    public ClinicBookingDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ClinicBookingDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=clinicbooking;Username=postgres;Password=postgres");
        return new ClinicBookingDbContext(optionsBuilder.Options);
    }
}
