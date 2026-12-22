using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.DeleteWarrantyClaim;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.DeleteWarrantyClaim;

[ApiController]
public sealed class DeleteWarrantyClaimController : ControllerBase
{
    [HttpDelete("/api/claims/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteWarrantyClaimResult>>(new DeleteWarrantyClaimCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
