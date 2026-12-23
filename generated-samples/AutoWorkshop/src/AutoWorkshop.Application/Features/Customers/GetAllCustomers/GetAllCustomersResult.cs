namespace AutoWorkshop.Application.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersResult(Guid Id, string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetAllCustomersResult.From(entity));</c>
    /// </summary>
    public static GetAllCustomersResult From(global::AutoWorkshop.Domain.Entities.Customer entity) => new(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetAllCustomersResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Customer, GetAllCustomersResult>> Projection { get; } =
        entity => new GetAllCustomersResult(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact);
}
