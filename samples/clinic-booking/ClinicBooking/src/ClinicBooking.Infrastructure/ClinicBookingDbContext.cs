using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure;

public sealed class ClinicBookingDbContext : DbContext, IClinicBookingDbContext
{
    public ClinicBookingDbContext(DbContextOptions<ClinicBookingDbContext> options) : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Practitioner> Practitioners => Set<Practitioner>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentNote> AppointmentNotes => Set<AppointmentNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicBookingDbContext).Assembly);
    }
}
