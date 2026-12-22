using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.CreateCategory;

public sealed class CreateCategoryHandler : IRequestHandler<CreateCategoryCommand, Result<CreateCategoryResult>>
{

    private readonly ShopApiDbContext dbContext;

    public CreateCategoryHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateCategoryResult>> Handle(CreateCategoryCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Category
        {
            Id = Guid.NewGuid(),
            Name = message.Name,
            Slug = message.Slug,
            ParentCategoryId = message.ParentCategoryId,
        };
        dbContext.Categories.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateCategoryResult>.Success(new CreateCategoryResult(entity.Id));
        // </architect:region>
    }
}
