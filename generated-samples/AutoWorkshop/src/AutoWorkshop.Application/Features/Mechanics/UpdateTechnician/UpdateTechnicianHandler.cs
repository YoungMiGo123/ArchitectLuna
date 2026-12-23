using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateTechnician;

public sealed class UpdateTechnicianHandler : IRequestHandler<UpdateTechnicianCommand, Result<UpdateTechnicianResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateTechnicianHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateTechnicianResult>> Handle(UpdateTechnicianCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Technicians.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateTechnicianResult>.Failure(Error.NotFound($"Technician '{message.Id}' was not found."));
        }

        entity.FullName = message.FullName;
        entity.HourlyRateCents = message.HourlyRateCents;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateTechnicianResult>.Success(new UpdateTechnicianResult(entity.Id));
        // </architect:region>
    }
}
