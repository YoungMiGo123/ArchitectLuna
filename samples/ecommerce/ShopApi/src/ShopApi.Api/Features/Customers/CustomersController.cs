using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Customers.CreateCustomer;
using ShopApi.Features.Customers.CreateCustomer.Contracts;
using ShopApi.Features.Customers.DeleteCustomer;
using ShopApi.Features.Customers.GetAllCustomers;
using ShopApi.Features.Customers.GetAllCustomers.Contracts;
using ShopApi.Features.Customers.GetCustomerById;
using ShopApi.Features.Customers.GetCustomerById.Contracts;
using ShopApi.Features.Customers.UpdateCustomer;
using ShopApi.Features.Customers.UpdateCustomer.Contracts;
using ShopApi.Responses;
using ShopApi.Results;

namespace ShopApi.Features.Customers;

/// <summary>
/// Every command and query of this feature, under /api/customers. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateCustomerResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateCustomer(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/customers/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateCustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteCustomer(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteCustomerCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetCustomerByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCustomerById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ShopApi.Responses.PagedResponse<GetAllCustomersResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllCustomers([FromQuery] GetAllCustomersQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new ShopApi.Responses.PagedResponse<GetAllCustomersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }
}
