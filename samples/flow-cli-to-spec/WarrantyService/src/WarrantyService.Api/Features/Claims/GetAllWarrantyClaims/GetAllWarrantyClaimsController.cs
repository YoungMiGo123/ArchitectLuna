using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.GetAllWarrantyClaims;
using WarrantyService.Features.Claims.GetAllWarrantyClaims.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.GetAllWarrantyClaims;

[ApiController]
public sealed class GetAllWarrantyClaimsController : ControllerBase
{
    [HttpGet("/api/claims")]
    [ProducesResponseType(typeof(ApiResponse<WarrantyService.Responses.PagedResponse<GetAllWarrantyClaimsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllWarrantyClaimsQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllWarrantyClaimsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new WarrantyService.Responses.PagedResponse<GetAllWarrantyClaimsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
