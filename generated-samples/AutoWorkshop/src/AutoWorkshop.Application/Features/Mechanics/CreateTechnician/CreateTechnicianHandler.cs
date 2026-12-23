using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;

namespace AutoWorkshop.Application.Features.Mechanics.CreateTechnician;

public sealed class CreateTechnicianHandler : IRequestHandler<CreateTechnicianCommand, Result<CreateTechnicianResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateTechnicianHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateTechnicianResult>> Handle(CreateTechnicianCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        // Hand-written: this note moves with the handler when the entity is renamed.
        var entity = new Technician
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            HourlyRateCents = message.HourlyRateCents,
        };
        dbContext.Technicians.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateTechnicianResult>.Success(new CreateTechnicianResult(entity.Id));
        // </architect:region>
    }
}
