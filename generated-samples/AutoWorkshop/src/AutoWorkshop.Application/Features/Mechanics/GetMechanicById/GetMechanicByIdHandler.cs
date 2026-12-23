using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.GetMechanicById;

public sealed class GetMechanicByIdHandler : IRequestHandler<GetMechanicByIdQuery, Result<GetMechanicByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetMechanicByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetMechanicByIdResult>> Handle(GetMechanicByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Mechanics.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetMechanicByIdResult>.Failure(Error.NotFound($"Mechanic '{message.Id}' was not found."));
        }

        return Result<GetMechanicByIdResult>.Success(new GetMechanicByIdResult(entity.Id, entity.FullName, entity.HourlyRateCents));
        // </architect:region>
    }
}
