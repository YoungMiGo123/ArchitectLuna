using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.UpdateWarrantyClaim;
using WarrantyService.Features.Claims.UpdateWarrantyClaim.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.UpdateWarrantyClaim;

[ApiController]
public sealed class UpdateWarrantyClaimController : ControllerBase
{
    [HttpPut("/api/claims/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdateWarrantyClaimResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdateWarrantyClaimRequest request, IValidator<UpdateWarrantyClaimCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<UpdateWarrantyClaimResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
