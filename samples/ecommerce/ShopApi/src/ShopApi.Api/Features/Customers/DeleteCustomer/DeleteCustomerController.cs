using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Customers.DeleteCustomer;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Customers.DeleteCustomer;

[ApiController]
public sealed class DeleteCustomerController : ControllerBase
{
    [HttpDelete("/api/customers/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteCustomerCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
