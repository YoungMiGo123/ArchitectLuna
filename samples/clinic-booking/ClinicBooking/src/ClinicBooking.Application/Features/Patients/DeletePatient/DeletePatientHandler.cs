using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Patients.DeletePatient;

public sealed class DeletePatientHandler : IRequestHandler<DeletePatientCommand, Result<DeletePatientResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public DeletePatientHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeletePatientResult>> Handle(DeletePatientCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Patients.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeletePatientResult>.Failure(Error.NotFound($"Patient '{message.Id}' was not found."));
        }

        dbContext.Patients.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeletePatientResult>.Success(new DeletePatientResult(message.Id));
        // </architect:region>
    }
}
