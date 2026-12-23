using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetServiceJobById;

public sealed class GetServiceJobByIdHandler : IRequestHandler<GetServiceJobByIdQuery, Result<GetServiceJobByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetServiceJobByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetServiceJobByIdResult>> Handle(GetServiceJobByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.ServiceJobs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetServiceJobByIdResult>.Failure(Error.NotFound($"ServiceJob '{message.Id}' was not found."));
        }

        return Result<GetServiceJobByIdResult>.Success(new GetServiceJobByIdResult(entity.Id, entity.VehicleId, entity.Description, entity.Notes, entity.BookedFor, entity.LabourCents, entity.Status, entity.CompletedAt, entity.MechanicId));
        // </architect:region>
    }
}
