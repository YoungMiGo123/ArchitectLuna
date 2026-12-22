using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById;

public sealed class GetAppointmentNoteByIdHandler : IRequestHandler<GetAppointmentNoteByIdQuery, Result<GetAppointmentNoteByIdResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetAppointmentNoteByIdHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetAppointmentNoteByIdResult>> Handle(GetAppointmentNoteByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.AppointmentNotes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetAppointmentNoteByIdResult>.Failure(Error.NotFound($"AppointmentNote '{message.Id}' was not found."));
        }

        return Result<GetAppointmentNoteByIdResult>.Success(new GetAppointmentNoteByIdResult(entity.Id, entity.AppointmentId, entity.AuthorId, entity.Text));
        // </architect:region>
    }
}
