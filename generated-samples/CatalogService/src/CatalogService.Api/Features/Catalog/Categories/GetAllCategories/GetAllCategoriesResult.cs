namespace CatalogService.Features.Catalog.Categories.GetAllCategories;

public sealed record GetAllCategoriesResult(Guid Id, string Name, string Slug)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllCategoriesResult.From(entity));</c>
    /// </summary>
    public static GetAllCategoriesResult From(global::CatalogService.Persistence.Entities.Category entity) => new(entity.Id, entity.Name, entity.Slug);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllCategoriesResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::CatalogService.Persistence.Entities.Category, GetAllCategoriesResult>> Projection { get; } =
        entity => new GetAllCategoriesResult(entity.Id, entity.Name, entity.Slug);
}
