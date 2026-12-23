namespace AutoWorkshop.Application.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdResult(Guid Id, string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact)
{
    /// <summary>
    /// Builds this result from an entity. Generated and kept in step with the entity's fields, so code that
    /// calls it keeps compiling when fields are added or removed: <c>return Result&lt;T&gt;.Success(GetCustomerByIdResult.From(entity));</c>
    /// </summary>
    public static GetCustomerByIdResult From(global::AutoWorkshop.Domain.Entities.Customer entity) => new(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact);

    /// <summary>The same as an expression the database can run: <c>query.Select(GetCustomerByIdResult.Projection)</c>.</summary>
    public static global::System.Linq.Expressions.Expression<global::System.Func<global::AutoWorkshop.Domain.Entities.Customer, GetCustomerByIdResult>> Projection { get; } =
        entity => new GetCustomerByIdResult(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact);
}
