using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.DeleteCategory;

public sealed class DeleteCategoryHandler : IRequestHandler<DeleteCategoryCommand, Result<DeleteCategoryResult>>
{

    private readonly ShopApiDbContext dbContext;

    public DeleteCategoryHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteCategoryResult>> Handle(DeleteCategoryCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteCategoryResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        dbContext.Categories.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteCategoryResult>.Success(new DeleteCategoryResult(message.Id));
        // </architect:region>
    }
}
