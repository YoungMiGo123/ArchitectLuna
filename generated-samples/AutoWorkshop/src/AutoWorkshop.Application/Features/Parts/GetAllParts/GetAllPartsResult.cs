namespace AutoWorkshop.Application.Features.Parts.GetAllParts;

public sealed record GetAllPartsResult(Guid Id, string Sku, string Name, long PriceCents, int StockQuantity)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllPartsResult.From(entity));</c>
    /// </summary>
    public static GetAllPartsResult From(global::AutoWorkshop.Domain.Entities.Part entity) => new(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllPartsResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Part, GetAllPartsResult>> Projection { get; } =
        entity => new GetAllPartsResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity);
}
