using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.GetAppointmentById;

public sealed class GetAppointmentByIdHandler : IRequestHandler<GetAppointmentByIdQuery, Result<GetAppointmentByIdResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetAppointmentByIdHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetAppointmentByIdResult>> Handle(GetAppointmentByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Appointments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetAppointmentByIdResult>.Failure(Error.NotFound($"Appointment '{message.Id}' was not found."));
        }

        return Result<GetAppointmentByIdResult>.Success(new GetAppointmentByIdResult(entity.Id, entity.PatientId, entity.PractitionerId, entity.StartsAt, entity.EndsAt, entity.Status, entity.Reason));
        // </architect:region>
    }
}
