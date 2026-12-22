using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Products.GetProductById;

[NonTransactional] // opens and saves its own short-lived context
public static class GetProductByIdHandler
{
    public static async Task<Result<GetProductByIdResult>> Handle(GetProductByIdQuery message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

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
