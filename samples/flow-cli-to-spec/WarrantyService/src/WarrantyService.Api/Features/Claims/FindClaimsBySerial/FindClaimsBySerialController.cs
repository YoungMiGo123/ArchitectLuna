using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.FindClaimsBySerial;
using WarrantyService.Features.Claims.FindClaimsBySerial.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.FindClaimsBySerial;

[ApiController]
public sealed class FindClaimsBySerialController : ControllerBase
{
    [HttpGet("/api/claims/find-claims-by-serial")]
    [ProducesResponseType(typeof(ApiResponse<FindClaimsBySerialResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] FindClaimsBySerialQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<FindClaimsBySerialResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
