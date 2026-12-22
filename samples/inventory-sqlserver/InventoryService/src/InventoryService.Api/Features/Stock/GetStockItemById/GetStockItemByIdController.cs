using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Stock.GetStockItemById;
using InventoryService.Application.Features.Stock.GetStockItemById.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Stock.GetStockItemById;

[ApiController]
public sealed class GetStockItemByIdController : ControllerBase
{
    [HttpGet("/api/stock/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetStockItemByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetStockItemByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
