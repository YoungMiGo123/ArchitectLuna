using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.GetProductById;

public sealed class GetProductByIdHandler : IRequestHandler<GetProductByIdQuery, Result<GetProductByIdResult>>
{

    private readonly ShopApiDbContext dbContext;

    public GetProductByIdHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetProductByIdResult>> Handle(GetProductByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetProductByIdResult>.Failure(Error.NotFound($"Product '{message.Id}' was not found."));
        }

        return Result<GetProductByIdResult>.Success(new GetProductByIdResult(entity.Id, entity.Sku, entity.Name, entity.Description, entity.PriceCents, entity.Currency, entity.IsPublished));
        // </architect:region>
    }
}
