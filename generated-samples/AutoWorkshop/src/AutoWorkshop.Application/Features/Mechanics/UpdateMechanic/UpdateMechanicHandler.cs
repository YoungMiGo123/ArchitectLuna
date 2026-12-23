using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.UpdateMechanic;

public sealed class UpdateMechanicHandler : IRequestHandler<UpdateMechanicCommand, Result<UpdateMechanicResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateMechanicHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateMechanicResult>> Handle(UpdateMechanicCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Mechanics.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateMechanicResult>.Failure(Error.NotFound($"Mechanic '{message.Id}' was not found."));
        }

        entity.FullName = message.FullName;
        entity.HourlyRateCents = message.HourlyRateCents;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateMechanicResult>.Success(new UpdateMechanicResult(entity.Id));
        // </architect:region>
    }
}
