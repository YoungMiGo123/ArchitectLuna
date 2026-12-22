using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Orders.CreateOrder;
using ShopApi.Features.Orders.CreateOrder.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Orders.CreateOrder;

[ApiController]
public sealed class CreateOrderController : ControllerBase
{
    [HttpPost("/api/orders")]

    [ProducesResponseType(typeof(ApiResponse<CreateOrderResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateOrderRequest request, IValidator<CreateOrderCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/orders/{value.Id}", value => value.ToResponse());
    }

}
