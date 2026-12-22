using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Persistence;
using ClinicBooking.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace ClinicBooking.Application.Features.Practitioners.DeletePractitioner;

public sealed class DeletePractitionerHandler : IRequestHandler<DeletePractitionerCommand, Result<DeletePractitionerResult>>
{

    private readonly IClinicBookingDbContext dbContext;

    public DeletePractitionerHandler(IClinicBookingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeletePractitionerResult>> Handle(DeletePractitionerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Practitioners.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeletePractitionerResult>.Failure(Error.NotFound($"Practitioner '{message.Id}' was not found."));
        }

        dbContext.Practitioners.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeletePractitionerResult>.Success(new DeletePractitionerResult(message.Id));
        // </architect:region>
    }
}
