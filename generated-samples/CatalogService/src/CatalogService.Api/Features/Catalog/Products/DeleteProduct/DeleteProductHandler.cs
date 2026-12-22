using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Products.DeleteProduct;

[NonTransactional] // opens and saves its own short-lived context
public static class DeleteProductHandler
{
    public static async Task<Result<DeleteProductResult>> Handle(DeleteProductCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Products.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteProductResult>.Failure(Error.NotFound($"Product '{message.Id}' was not found."));
        }

        dbContext.Products.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteProductResult>.Success(new DeleteProductResult(message.Id));
        // </architect:region>
    }
}
