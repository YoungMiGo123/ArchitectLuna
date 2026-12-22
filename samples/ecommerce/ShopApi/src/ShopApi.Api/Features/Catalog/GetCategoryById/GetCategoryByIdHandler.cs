using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.GetCategoryById;

public sealed class GetCategoryByIdHandler : IRequestHandler<GetCategoryByIdQuery, Result<GetCategoryByIdResult>>
{

    private readonly ShopApiDbContext dbContext;

    public GetCategoryByIdHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetCategoryByIdResult>> Handle(GetCategoryByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetCategoryByIdResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        return Result<GetCategoryByIdResult>.Success(new GetCategoryByIdResult(entity.Id, entity.Name, entity.Slug, entity.ParentCategoryId));
        // </architect:region>
    }
}
