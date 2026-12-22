
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Products.DeleteProduct;

public static class DeleteProductHandler
{
    public static async Task<Result<DeleteProductResult>> Handle(DeleteProductCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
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
