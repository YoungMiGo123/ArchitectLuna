using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.UpdateCategory;

public sealed class UpdateCategoryHandler : IRequestHandler<UpdateCategoryCommand, Result<UpdateCategoryResult>>
{

    private readonly ShopApiDbContext dbContext;

    public UpdateCategoryHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateCategoryResult>> Handle(UpdateCategoryCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateCategoryResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        entity.Name = message.Name;
        entity.Slug = message.Slug;
        entity.ParentCategoryId = message.ParentCategoryId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateCategoryResult>.Success(new UpdateCategoryResult(entity.Id));
        // </architect:region>
    }
}
