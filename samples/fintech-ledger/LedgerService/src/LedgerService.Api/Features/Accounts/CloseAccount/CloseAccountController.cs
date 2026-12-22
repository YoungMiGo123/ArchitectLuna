using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.CloseAccount;
using LedgerService.Application.Features.Accounts.CloseAccount.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Accounts.CloseAccount;

[ApiController]
public sealed class CloseAccountController : ControllerBase
{
    [HttpPut("/api/accounts/{id}/close-account")]

    [ProducesResponseType(typeof(ApiResponse<CloseAccountResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, CloseAccountRequest request, IValidator<CloseAccountCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CloseAccountResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
