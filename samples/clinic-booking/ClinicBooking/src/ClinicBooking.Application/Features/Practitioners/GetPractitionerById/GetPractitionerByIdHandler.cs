using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Practitioners.GetPractitionerById;

public sealed class GetPractitionerByIdHandler : IRequestHandler<GetPractitionerByIdQuery, Result<GetPractitionerByIdResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetPractitionerByIdHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetPractitionerByIdResult>> Handle(GetPractitionerByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Practitioners.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetPractitionerByIdResult>.Failure(Error.NotFound($"Practitioner '{message.Id}' was not found."));
        }

        return Result<GetPractitionerByIdResult>.Success(new GetPractitionerByIdResult(entity.Id, entity.FullName, entity.Specialty, entity.ConsultationMinutes, entity.AcceptingNewPatients));
        // </architect:region>
    }
}
