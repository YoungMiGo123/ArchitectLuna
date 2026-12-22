using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Patients.UpdatePatient;

public sealed class UpdatePatientHandler : IRequestHandler<UpdatePatientCommand, Result<UpdatePatientResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public UpdatePatientHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdatePatientResult>> Handle(UpdatePatientCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Patients.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdatePatientResult>.Failure(Error.NotFound($"Patient '{message.Id}' was not found."));
        }

        entity.FirstName = message.FirstName;
        entity.LastName = message.LastName;
        entity.DateOfBirth = message.DateOfBirth;
        entity.Email = message.Email;
        entity.PhoneNumber = message.PhoneNumber;
        entity.MedicalAidNumber = message.MedicalAidNumber;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdatePatientResult>.Success(new UpdatePatientResult(entity.Id));
        // </architect:region>
    }
}
