
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Products.UpdateProduct;

public static class UpdateProductHandler
{
    public static async Task<Result<UpdateProductResult>> Handle(UpdateProductCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Products.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateProductResult>.Failure(Error.NotFound($"Product '{message.Id}' was not found."));
        }

        entity.Sku = message.Sku;
        entity.Name = message.Name;
        entity.PriceCents = message.PriceCents;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateProductResult>.Success(new UpdateProductResult(entity.Id));
        // </architect:region>
    }
}
