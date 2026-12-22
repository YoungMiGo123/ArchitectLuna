using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Warehouses.GetAllWarehouses;
using InventoryService.Application.Features.Warehouses.GetAllWarehouses.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Warehouses.GetAllWarehouses;

[ApiController]
public sealed class GetAllWarehousesController : ControllerBase
{
    [HttpGet("/api/warehouses")]
    [ProducesResponseType(typeof(ApiResponse<InventoryService.Api.Responses.PagedResponse<GetAllWarehousesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllWarehousesQuery query, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new InventoryService.Api.Responses.PagedResponse<GetAllWarehousesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
