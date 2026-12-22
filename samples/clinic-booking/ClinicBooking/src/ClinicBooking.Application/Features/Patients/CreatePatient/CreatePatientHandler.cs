using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Patients.CreatePatient;

public sealed class CreatePatientHandler : IRequestHandler<CreatePatientCommand, Result<CreatePatientResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public CreatePatientHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreatePatientResult>> Handle(CreatePatientCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Patient
        {
            Id = Guid.NewGuid(),
            FirstName = message.FirstName,
            LastName = message.LastName,
            DateOfBirth = message.DateOfBirth,
            Email = message.Email,
            PhoneNumber = message.PhoneNumber,
            MedicalAidNumber = message.MedicalAidNumber,
        };
        dbContext.Patients.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreatePatientResult>.Success(new CreatePatientResult(entity.Id));
        // </architect:region>
    }
}
