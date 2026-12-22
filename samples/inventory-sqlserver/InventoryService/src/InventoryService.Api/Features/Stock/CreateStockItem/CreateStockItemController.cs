using FluentValidation;
using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Stock.CreateStockItem;
using InventoryService.Application.Features.Stock.CreateStockItem.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Stock.CreateStockItem;

[ApiController]
public sealed class CreateStockItemController : ControllerBase
{
    [HttpPost("/api/stock")]

    [ProducesResponseType(typeof(ApiResponse<CreateStockItemResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateStockItemRequest request, IValidator<CreateStockItemCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/stock/{value.Id}", value => value.ToResponse());
    }

}
