using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Stock.FindLowStock;
using InventoryService.Application.Features.Stock.FindLowStock.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Stock.FindLowStock;

[ApiController]
public sealed class FindLowStockController : ControllerBase
{
    [HttpGet("/api/stock/find-low-stock/{warehouseId}")]
    [ProducesResponseType(typeof(ApiResponse<FindLowStockResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid warehouseId, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new FindLowStockQuery(warehouseId), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
