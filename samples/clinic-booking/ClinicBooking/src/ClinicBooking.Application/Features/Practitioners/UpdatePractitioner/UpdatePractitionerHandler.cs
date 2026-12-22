using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Practitioners.UpdatePractitioner;

public sealed class UpdatePractitionerHandler : IRequestHandler<UpdatePractitionerCommand, Result<UpdatePractitionerResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public UpdatePractitionerHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdatePractitionerResult>> Handle(UpdatePractitionerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Practitioners.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdatePractitionerResult>.Failure(Error.NotFound($"Practitioner '{message.Id}' was not found."));
        }

        entity.FullName = message.FullName;
        entity.Specialty = message.Specialty;
        entity.ConsultationMinutes = message.ConsultationMinutes;
        entity.AcceptingNewPatients = message.AcceptingNewPatients;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdatePractitionerResult>.Success(new UpdatePractitionerResult(entity.Id));
        // </architect:region>
    }
}
