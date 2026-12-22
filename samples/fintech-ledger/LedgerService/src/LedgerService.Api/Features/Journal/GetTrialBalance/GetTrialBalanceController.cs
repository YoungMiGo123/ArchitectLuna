using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.GetTrialBalance;
using LedgerService.Application.Features.Journal.GetTrialBalance.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.GetTrialBalance;

[ApiController]
public sealed class GetTrialBalanceController : ControllerBase
{
    [HttpGet("/api/journal/get-trial-balance")]
    [ProducesResponseType(typeof(ApiResponse<GetTrialBalanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetTrialBalanceQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetTrialBalanceResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
