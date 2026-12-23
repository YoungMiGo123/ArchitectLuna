namespace CatalogService.Features.Catalog.Products.GetAllProducts;

public sealed record GetAllProductsResult(Guid Id, string Sku, string Name, long PriceCents)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllProductsResult.From(entity));</c>
    /// </summary>
    public static GetAllProductsResult From(global::CatalogService.Persistence.Entities.Product entity) => new(entity.Id, entity.Sku, entity.Name, entity.PriceCents);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllProductsResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::CatalogService.Persistence.Entities.Product, GetAllProductsResult>> Projection { get; } =
        entity => new GetAllProductsResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents);
}
