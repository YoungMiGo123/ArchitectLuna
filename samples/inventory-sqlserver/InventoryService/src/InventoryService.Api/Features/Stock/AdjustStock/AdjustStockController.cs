using FluentValidation;
using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Stock.AdjustStock;
using InventoryService.Application.Features.Stock.AdjustStock.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Stock.AdjustStock;

[ApiController]
public sealed class AdjustStockController : ControllerBase
{
    [HttpPut("/api/stock/{id}/adjust-stock")]

    [ProducesResponseType(typeof(ApiResponse<AdjustStockResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, AdjustStockRequest request, IValidator<AdjustStockCommand> validator, ISender sender, CancellationToken cancellationToken)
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
