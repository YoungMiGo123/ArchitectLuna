using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Patients.GetPatientById;

public sealed class GetPatientByIdHandler : IRequestHandler<GetPatientByIdQuery, Result<GetPatientByIdResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public GetPatientByIdHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetPatientByIdResult>> Handle(GetPatientByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetPatientByIdResult>.Failure(Error.NotFound($"Patient '{message.Id}' was not found."));
        }

        return Result<GetPatientByIdResult>.Success(new GetPatientByIdResult(entity.Id, entity.FirstName, entity.LastName, entity.DateOfBirth, entity.Email, entity.PhoneNumber, entity.MedicalAidNumber));
        // </architect:region>
    }
}
