using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.ApproveClaim;
using WarrantyService.Features.Claims.ApproveClaim.Contracts;
using WarrantyService.Features.Claims.CreateWarrantyClaim;
using WarrantyService.Features.Claims.CreateWarrantyClaim.Contracts;
using WarrantyService.Features.Claims.DeleteWarrantyClaim;
using WarrantyService.Features.Claims.FindClaimsBySerial;
using WarrantyService.Features.Claims.FindClaimsBySerial.Contracts;
using WarrantyService.Features.Claims.GetAllWarrantyClaims;
using WarrantyService.Features.Claims.GetAllWarrantyClaims.Contracts;
using WarrantyService.Features.Claims.GetWarrantyClaimById;
using WarrantyService.Features.Claims.GetWarrantyClaimById.Contracts;
using WarrantyService.Features.Claims.UpdateWarrantyClaim;
using WarrantyService.Features.Claims.UpdateWarrantyClaim.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;

namespace WarrantyService.Features.Claims;

/// <summary>
/// Every command and query of this feature, under /api/claims. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ClaimsController(IMessageBus bus) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateWarrantyClaimResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateWarrantyClaim(CreateWarrantyClaimRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<CreateWarrantyClaimResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/claims/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateWarrantyClaimResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateWarrantyClaim(Guid id, UpdateWarrantyClaimRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<UpdateWarrantyClaimResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteWarrantyClaim(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteWarrantyClaimResult>>(new DeleteWarrantyClaimCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPut("{id}/approve-claim")]
    [ProducesResponseType(typeof(ApiResponse<ApproveClaimResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ApproveClaim(Guid id, ApproveClaimRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<ApproveClaimResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetWarrantyClaimByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetWarrantyClaimById(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetWarrantyClaimByIdResult>>(new GetWarrantyClaimByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<WarrantyService.Responses.PagedResponse<GetAllWarrantyClaimsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllWarrantyClaims([FromQuery] GetAllWarrantyClaimsQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllWarrantyClaimsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new WarrantyService.Responses.PagedResponse<GetAllWarrantyClaimsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("find-claims-by-serial")]
    [ProducesResponseType(typeof(ApiResponse<FindClaimsBySerialResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> FindClaimsBySerial([FromQuery] FindClaimsBySerialQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<FindClaimsBySerialResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
