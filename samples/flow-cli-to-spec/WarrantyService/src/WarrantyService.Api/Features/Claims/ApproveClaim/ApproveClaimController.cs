using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.ApproveClaim;
using WarrantyService.Features.Claims.ApproveClaim.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.ApproveClaim;

[ApiController]
public sealed class ApproveClaimController : ControllerBase
{
    [HttpPut("/api/claims/{id}/approve-claim")]

    [ProducesResponseType(typeof(ApiResponse<ApproveClaimResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ApproveClaimRequest request, IValidator<ApproveClaimCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<ApproveClaimResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
