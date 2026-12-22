using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Products.UpdateProduct;

[NonTransactional] // opens and saves its own short-lived context
public static class UpdateProductHandler
{
    public static async Task<Result<UpdateProductResult>> Handle(UpdateProductCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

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
