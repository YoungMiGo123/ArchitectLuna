using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Customers.UpdateCustomer;
using ShopApi.Features.Customers.UpdateCustomer.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Customers.UpdateCustomer;

[ApiController]
public sealed class UpdateCustomerController : ControllerBase
{
    [HttpPut("/api/customers/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdateCustomerResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdateCustomerRequest request, IValidator<UpdateCustomerCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
