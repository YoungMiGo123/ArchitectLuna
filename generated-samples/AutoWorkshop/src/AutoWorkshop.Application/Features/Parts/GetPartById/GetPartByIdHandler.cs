using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Parts.GetPartById;

public sealed class GetPartByIdHandler : IRequestHandler<GetPartByIdQuery, Result<GetPartByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetPartByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetPartByIdResult>> Handle(GetPartByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Parts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetPartByIdResult>.Failure(Error.NotFound($"Part '{message.Id}' was not found."));
        }

        return Result<GetPartByIdResult>.Success(new GetPartByIdResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity));
        // </architect:region>
    }
}
