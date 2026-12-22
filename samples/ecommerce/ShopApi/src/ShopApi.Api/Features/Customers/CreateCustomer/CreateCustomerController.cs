using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Customers.CreateCustomer;
using ShopApi.Features.Customers.CreateCustomer.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Customers.CreateCustomer;

[ApiController]
public sealed class CreateCustomerController : ControllerBase
{
    [HttpPost("/api/customers")]

    [ProducesResponseType(typeof(ApiResponse<CreateCustomerResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateCustomerRequest request, IValidator<CreateCustomerCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/customers/{value.Id}", value => value.ToResponse());
    }

}
