// These usings are here for your code below. Need more? Put `global using ...;` in a file of your own.
#pragma warning disable IDE0005
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;
#pragma warning restore IDE0005

namespace CatalogService.Features.Catalog.Products.FindBySku;

[NonTransactional] // opens and saves its own short-lived context
public static class FindBySkuHandler
{
    public static async Task<Result<FindBySkuResult>> Handle(
        FindBySkuQuery message,
        IDbContextFactory<CatalogServiceDbContext> dbContextFactory,
        // Add your own services here, each ending with a comma:
        // <architect:region name="services">
        // </architect:region>
        CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        throw new NotImplementedException();
        // </architect:region>
    }
}
