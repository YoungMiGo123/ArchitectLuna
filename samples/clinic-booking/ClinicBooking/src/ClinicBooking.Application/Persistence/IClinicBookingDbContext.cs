using ClinicBooking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Persistence;

public interface IClinicBookingDbContext
{
    DbSet<Patient> Patients { get; }
    DbSet<Practitioner> Practitioners { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<AppointmentNote> AppointmentNotes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
