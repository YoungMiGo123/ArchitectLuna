using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.DeleteAppointmentNote;

public sealed class DeleteAppointmentNoteHandler : IRequestHandler<DeleteAppointmentNoteCommand, Result<DeleteAppointmentNoteResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public DeleteAppointmentNoteHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteAppointmentNoteResult>> Handle(DeleteAppointmentNoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.AppointmentNotes.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteAppointmentNoteResult>.Failure(Error.NotFound($"AppointmentNote '{message.Id}' was not found."));
        }

        dbContext.AppointmentNotes.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteAppointmentNoteResult>.Success(new DeleteAppointmentNoteResult(message.Id));
        // </architect:region>
    }
}
