
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Products.GetProductById;

public static class GetProductByIdHandler
{
    public static async Task<Result<GetProductByIdResult>> Handle(GetProductByIdQuery message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetProductByIdResult>.Failure(Error.NotFound($"Product '{message.Id}' was not found."));
        }

        return Result<GetProductByIdResult>.Success(new GetProductByIdResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents));
        // </architect:region>
    }
}
