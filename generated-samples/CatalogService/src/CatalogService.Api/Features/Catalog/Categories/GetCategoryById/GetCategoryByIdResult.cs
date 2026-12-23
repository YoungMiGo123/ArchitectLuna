namespace CatalogService.Features.Catalog.Categories.GetCategoryById;

public sealed record GetCategoryByIdResult(Guid Id, string Name, string Slug)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetCategoryByIdResult.From(entity));</c>
    /// </summary>
    public static GetCategoryByIdResult From(global::CatalogService.Persistence.Entities.Category entity) => new(entity.Id, entity.Name, entity.Slug);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetCategoryByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::CatalogService.Persistence.Entities.Category, GetCategoryByIdResult>> Projection { get; } =
        entity => new GetCategoryByIdResult(entity.Id, entity.Name, entity.Slug);
}
