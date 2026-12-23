namespace CatalogService.Features.Catalog.Products.GetProductById;

public sealed record GetProductByIdResult(Guid Id, string Sku, string Name, long PriceCents)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetProductByIdResult.From(entity));</c>
    /// </summary>
    public static GetProductByIdResult From(global::CatalogService.Persistence.Entities.Product entity) => new(entity.Id, entity.Sku, entity.Name, entity.PriceCents);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetProductByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::CatalogService.Persistence.Entities.Product, GetProductByIdResult>> Projection { get; } =
        entity => new GetProductByIdResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents);
}
