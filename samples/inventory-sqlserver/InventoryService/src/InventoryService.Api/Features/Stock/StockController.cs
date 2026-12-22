using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Stock.AdjustStock;
using InventoryService.Application.Features.Stock.AdjustStock.Contracts;
using InventoryService.Application.Features.Stock.CreateStockItem;
using InventoryService.Application.Features.Stock.CreateStockItem.Contracts;
using InventoryService.Application.Features.Stock.DeleteStockItem;
using InventoryService.Application.Features.Stock.FindLowStock;
using InventoryService.Application.Features.Stock.FindLowStock.Contracts;
using InventoryService.Application.Features.Stock.GetAllStockItems;
using InventoryService.Application.Features.Stock.GetAllStockItems.Contracts;
using InventoryService.Application.Features.Stock.GetStockItemById;
using InventoryService.Application.Features.Stock.GetStockItemById.Contracts;
using InventoryService.Application.Features.Stock.UpdateStockItem;
using InventoryService.Application.Features.Stock.UpdateStockItem.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Api.Features.Stock;

/// <summary>
/// Every command and query of this feature, under /api/stock. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class StockController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateStockItemResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateStockItem(CreateStockItemRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/stock/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateStockItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateStockItem(Guid id, UpdateStockItemRequest request, CancellationToken cancellationToken)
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
    public async Task<IActionResult> DeleteStockItem(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteStockItemCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPut("{id}/adjust-stock")]
    [ProducesResponseType(typeof(ApiResponse<AdjustStockResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AdjustStock(Guid id, AdjustStockRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetStockItemByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetStockItemById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetStockItemByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<InventoryService.Api.Responses.PagedResponse<GetAllStockItemsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllStockItems([FromQuery] GetAllStockItemsQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new InventoryService.Api.Responses.PagedResponse<GetAllStockItemsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("find-low-stock/{warehouseId}")]
    [ProducesResponseType(typeof(ApiResponse<FindLowStockResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> FindLowStock(Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new FindLowStockQuery(warehouseId), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
