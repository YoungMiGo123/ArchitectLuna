using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.CreateLedgerAccount;
using LedgerService.Application.Features.Accounts.CreateLedgerAccount.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Accounts.CreateLedgerAccount;

[ApiController]
public sealed class CreateLedgerAccountController : ControllerBase
{
    [HttpPost("/api/accounts")]

    [ProducesResponseType(typeof(ApiResponse<CreateLedgerAccountResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateLedgerAccountRequest request, IValidator<CreateLedgerAccountCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreateLedgerAccountResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/accounts/{value.Id}", value => value.ToResponse());
    }

}
