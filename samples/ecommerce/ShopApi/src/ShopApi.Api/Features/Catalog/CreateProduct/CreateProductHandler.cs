using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.CreateProduct;

public sealed class CreateProductHandler : IRequestHandler<CreateProductCommand, Result<CreateProductResult>>
{

    private readonly ShopApiDbContext dbContext;

    public CreateProductHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateProductResult>> Handle(CreateProductCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Product
        {
            Id = Guid.NewGuid(),
            Sku = message.Sku,
            Name = message.Name,
            Description = message.Description,
            PriceCents = message.PriceCents,
            Currency = message.Currency,
            IsPublished = message.IsPublished,
        };
        dbContext.Products.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateProductResult>.Success(new CreateProductResult(entity.Id));
        // </architect:region>
    }
}
