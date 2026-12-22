using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Practitioners.CreatePractitioner;

public sealed class CreatePractitionerHandler : IRequestHandler<CreatePractitionerCommand, Result<CreatePractitionerResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public CreatePractitionerHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreatePractitionerResult>> Handle(CreatePractitionerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Practitioner
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            Specialty = message.Specialty,
            ConsultationMinutes = message.ConsultationMinutes,
            AcceptingNewPatients = message.AcceptingNewPatients,
        };
        dbContext.Practitioners.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreatePractitionerResult>.Success(new CreatePractitionerResult(entity.Id));
        // </architect:region>
    }
}
