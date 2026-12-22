using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;

public sealed class CreateAppointmentNoteHandler : IRequestHandler<CreateAppointmentNoteCommand, Result<CreateAppointmentNoteResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public CreateAppointmentNoteHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateAppointmentNoteResult>> Handle(CreateAppointmentNoteCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new AppointmentNote
        {
            Id = Guid.NewGuid(),
            AppointmentId = message.AppointmentId,
            AuthorId = message.AuthorId,
            Text = message.Text,
        };
        dbContext.AppointmentNotes.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateAppointmentNoteResult>.Success(new CreateAppointmentNoteResult(entity.Id));
        // </architect:region>
    }
}
