using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WarrantyService.Common.Results;
using WarrantyService.Features.Claims.CreateWarrantyClaim;
using WarrantyService.Features.Claims.CreateWarrantyClaim.Contracts;
using WarrantyService.Responses;
using WarrantyService.Results;
using Wolverine;


namespace WarrantyService.Features.Claims.CreateWarrantyClaim;

[ApiController]
public sealed class CreateWarrantyClaimController : ControllerBase
{
    [HttpPost("/api/claims")]

    [ProducesResponseType(typeof(ApiResponse<CreateWarrantyClaimResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateWarrantyClaimRequest request, IValidator<CreateWarrantyClaimCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreateWarrantyClaimResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/claims/{value.Id}", value => value.ToResponse());
    }

}
