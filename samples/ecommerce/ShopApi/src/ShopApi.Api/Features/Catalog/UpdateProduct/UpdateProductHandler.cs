using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.UpdateProduct;

public sealed class UpdateProductHandler : IRequestHandler<UpdateProductCommand, Result<UpdateProductResult>>
{

    private readonly ShopApiDbContext dbContext;

    public UpdateProductHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateProductResult>> Handle(UpdateProductCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Products.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateProductResult>.Failure(Error.NotFound($"Product '{message.Id}' was not found."));
        }

        entity.Sku = message.Sku;
        entity.Name = message.Name;
        entity.Description = message.Description;
        entity.PriceCents = message.PriceCents;
        entity.Currency = message.Currency;
        entity.IsPublished = message.IsPublished;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateProductResult>.Success(new UpdateProductResult(entity.Id));
        // </architect:region>
    }
}
