using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Parts.CreatePart;

public sealed class CreatePartHandler : IRequestHandler<CreatePartCommand, Result<CreatePartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreatePartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreatePartResult>> Handle(CreatePartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        if (await dbContext.Parts.AnyAsync(x => x.Sku == message.Sku, cancellationToken))
        {
            return Result<CreatePartResult>.Failure(Error.Conflict("Another Part already has this Sku."));
        }

        var entity = new Part
        {
            Id = Guid.NewGuid(),
            Sku = message.Sku,
            Name = message.Name,
            PriceCents = message.PriceCents,
            StockQuantity = message.StockQuantity,
        };
        dbContext.Parts.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreatePartResult>.Success(new CreatePartResult(entity.Id));
        // </architect:region>
    }
}
