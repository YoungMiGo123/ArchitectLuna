namespace AutoWorkshop.Application.Features.Parts.GetPartById;

public sealed record GetPartByIdResult(Guid Id, string Sku, string Name, long PriceCents, int StockQuantity)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetPartByIdResult.From(entity));</c>
    /// </summary>
    public static GetPartByIdResult From(global::AutoWorkshop.Domain.Entities.Part entity) => new(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetPartByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Part, GetPartByIdResult>> Projection { get; } =
        entity => new GetPartByIdResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity);
}
