using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.UpdateAppointment;

public sealed class UpdateAppointmentHandler : IRequestHandler<UpdateAppointmentCommand, Result<UpdateAppointmentResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public UpdateAppointmentHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateAppointmentResult>> Handle(UpdateAppointmentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Appointments.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateAppointmentResult>.Failure(Error.NotFound($"Appointment '{message.Id}' was not found."));
        }

        entity.PatientId = message.PatientId;
        entity.PractitionerId = message.PractitionerId;
        entity.StartsAt = message.StartsAt;
        entity.EndsAt = message.EndsAt;
        entity.Status = message.Status;
        entity.Reason = message.Reason;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateAppointmentResult>.Success(new UpdateAppointmentResult(entity.Id));
        // </architect:region>
    }
}
