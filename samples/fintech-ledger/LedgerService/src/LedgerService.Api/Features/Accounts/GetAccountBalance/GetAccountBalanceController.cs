using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.GetAccountBalance;
using LedgerService.Application.Features.Accounts.GetAccountBalance.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Accounts.GetAccountBalance;

[ApiController]
public sealed class GetAccountBalanceController : ControllerBase
{
    [HttpGet("/api/accounts/get-account-balance")]
    [ProducesResponseType(typeof(ApiResponse<GetAccountBalanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAccountBalanceQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetAccountBalanceResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
