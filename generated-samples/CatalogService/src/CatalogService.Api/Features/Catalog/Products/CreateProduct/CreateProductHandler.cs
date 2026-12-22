using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Products.CreateProduct;

[NonTransactional] // opens and saves its own short-lived context
public static class CreateProductHandler
{
    public static async Task<Result<CreateProductResult>> Handle(CreateProductCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = new Product
        {
            Id = Guid.NewGuid(),
            Sku = message.Sku,
            Name = message.Name,
            PriceCents = message.PriceCents,
        };
        dbContext.Products.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateProductResult>.Success(new CreateProductResult(entity.Id));
        // </architect:region>
    }
}
