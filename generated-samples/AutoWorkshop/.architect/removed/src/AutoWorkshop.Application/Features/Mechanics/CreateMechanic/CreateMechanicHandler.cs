using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.CreateMechanic;

public sealed class CreateMechanicHandler : IRequestHandler<CreateMechanicCommand, Result<CreateMechanicResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateMechanicHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateMechanicResult>> Handle(CreateMechanicCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        // Hand-written: this note moves with the handler when the entity is renamed.
        var entity = new Mechanic
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            HourlyRateCents = message.HourlyRateCents,
        };
        dbContext.Mechanics.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateMechanicResult>.Success(new CreateMechanicResult(entity.Id));
        // </architect:region>
    }
}
