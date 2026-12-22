using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.GetWarrantyClaimById;
using WarrantyService.Features.Claims.GetWarrantyClaimById.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.GetWarrantyClaimById;

[ApiController]
public sealed class GetWarrantyClaimByIdController : ControllerBase
{
    [HttpGet("/api/claims/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetWarrantyClaimByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetWarrantyClaimByIdResult>>(new GetWarrantyClaimByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
