
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Products.CreateProduct;

public static class CreateProductHandler
{
    public static async Task<Result<CreateProductResult>> Handle(CreateProductCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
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
