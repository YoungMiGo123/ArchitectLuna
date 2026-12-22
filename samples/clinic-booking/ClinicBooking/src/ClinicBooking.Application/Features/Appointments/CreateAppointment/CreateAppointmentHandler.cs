using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.CreateAppointment;

public sealed class CreateAppointmentHandler : IRequestHandler<CreateAppointmentCommand, Result<CreateAppointmentResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public CreateAppointmentHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateAppointmentResult>> Handle(CreateAppointmentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = message.PatientId,
            PractitionerId = message.PractitionerId,
            StartsAt = message.StartsAt,
            EndsAt = message.EndsAt,
            Status = message.Status,
            Reason = message.Reason,
        };
        dbContext.Appointments.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateAppointmentResult>.Success(new CreateAppointmentResult(entity.Id));
        // </architect:region>
    }
}
