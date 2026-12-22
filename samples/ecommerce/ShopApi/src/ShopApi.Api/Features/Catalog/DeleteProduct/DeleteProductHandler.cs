using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.DeleteProduct;

public sealed class DeleteProductHandler : IRequestHandler<DeleteProductCommand, Result<DeleteProductResult>>
{

    private readonly ShopApiDbContext dbContext;

    public DeleteProductHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteProductResult>> Handle(DeleteProductCommand message, CancellationToken cancellationToken)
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
