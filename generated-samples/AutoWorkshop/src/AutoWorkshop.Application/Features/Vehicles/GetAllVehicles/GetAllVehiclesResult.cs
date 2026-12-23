namespace AutoWorkshop.Application.Features.Vehicles.GetAllVehicles;

public sealed record GetAllVehiclesResult(Guid Id, Guid CustomerId, string Registration, string Make, short Year, int Mileage, string? Colour, string Vin)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllVehiclesResult.From(entity));</c>
    /// </summary>
    public static GetAllVehiclesResult From(global::AutoWorkshop.Domain.Entities.Vehicle entity) => new(entity.Id, entity.CustomerId, entity.Registration, entity.Make, entity.Year, entity.Mileage, entity.Colour, entity.Vin);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllVehiclesResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Vehicle, GetAllVehiclesResult>> Projection { get; } =
        entity => new GetAllVehiclesResult(entity.Id, entity.CustomerId, entity.Registration, entity.Make, entity.Year, entity.Mileage, entity.Colour, entity.Vin);
}
