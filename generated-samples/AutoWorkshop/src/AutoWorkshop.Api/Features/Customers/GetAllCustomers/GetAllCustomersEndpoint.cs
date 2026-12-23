using AutoWorkshop.Api.Common;
using AutoWorkshop.Api.Responses;
using AutoWorkshop.Api.Results;
using AutoWorkshop.Application.Features.Customers.GetAllCustomers;
using AutoWorkshop.Application.Features.Customers.GetAllCustomers.Contracts;
using Mediator;

namespace AutoWorkshop.Api.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/customers", async ([AsParameters] GetAllCustomersQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new global::AutoWorkshop.Api.Responses.PagedResponse<GetAllCustomersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })
            .Produces<ApiResponse<global::AutoWorkshop.Api.Responses.PagedResponse<GetAllCustomersResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .WithTags("Customers");
    }
}
