using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;

public sealed class UpdateAppointmentNoteHandler : IRequestHandler<UpdateAppointmentNoteCommand, Result<UpdateAppointmentNoteResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public UpdateAppointmentNoteHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateAppointmentNoteResult>> Handle(UpdateAppointmentNoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.AppointmentNotes.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateAppointmentNoteResult>.Failure(Error.NotFound($"AppointmentNote '{message.Id}' was not found."));
        }

        entity.AppointmentId = message.AppointmentId;
        entity.AuthorId = message.AuthorId;
        entity.Text = message.Text;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateAppointmentNoteResult>.Success(new UpdateAppointmentNoteResult(entity.Id));
        // </architect:region>
    }
}
