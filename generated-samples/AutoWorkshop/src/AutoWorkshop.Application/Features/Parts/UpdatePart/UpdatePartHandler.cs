using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Parts.UpdatePart;

public sealed class UpdatePartHandler : IRequestHandler<UpdatePartCommand, Result<UpdatePartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdatePartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdatePartResult>> Handle(UpdatePartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Parts.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdatePartResult>.Failure(Error.NotFound($"Part '{message.Id}' was not found."));
        }

        if (await dbContext.Parts.AnyAsync(x => x.Id != message.Id && x.Sku == message.Sku, cancellationToken))
        {
            return Result<UpdatePartResult>.Failure(Error.Conflict("Another Part already has this Sku."));
        }

        entity.Sku = message.Sku;
        entity.Name = message.Name;
        entity.PriceCents = message.PriceCents;
        entity.StockQuantity = message.StockQuantity;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdatePartResult>.Success(new UpdatePartResult(entity.Id));
        // </architect:region>
    }
}
