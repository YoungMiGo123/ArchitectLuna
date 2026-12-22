using FluentValidation;
using InventoryService.Api.Responses;
using InventoryService.Api.Results;
using InventoryService.Application.Common.Results;
using InventoryService.Application.Features.Warehouses.DeleteWarehouse;
using Mediator;
using Microsoft.AspNetCore.Mvc;


namespace InventoryService.Api.Features.Warehouses.DeleteWarehouse;

[ApiController]
public sealed class DeleteWarehouseController : ControllerBase
{
    [HttpDelete("/api/warehouses/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteWarehouseCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
