using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Warehouses.GetWarehouseById;
using InventoryService.Application.Features.Warehouses.GetWarehouseById.Contracts;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Warehouses.GetWarehouseById;

[ApiController]
public sealed class GetWarehouseByIdController : ControllerBase
{
    [HttpGet("/api/warehouses/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetWarehouseByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWarehouseByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
