using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.DeleteAppointment;

public sealed class DeleteAppointmentHandler : IRequestHandler<DeleteAppointmentCommand, Result<DeleteAppointmentResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public DeleteAppointmentHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteAppointmentResult>> Handle(DeleteAppointmentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Appointments.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteAppointmentResult>.Failure(Error.NotFound($"Appointment '{message.Id}' was not found."));
        }

        dbContext.Appointments.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteAppointmentResult>.Success(new DeleteAppointmentResult(message.Id));
        // </architect:region>
    }
}
