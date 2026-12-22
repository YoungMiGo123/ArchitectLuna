using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Customers.GetCustomerById;
using ShopApi.Features.Customers.GetCustomerById.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Customers.GetCustomerById;

[ApiController]
public sealed class GetCustomerByIdController : ControllerBase
{
    [HttpGet("/api/customers/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetCustomerByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
