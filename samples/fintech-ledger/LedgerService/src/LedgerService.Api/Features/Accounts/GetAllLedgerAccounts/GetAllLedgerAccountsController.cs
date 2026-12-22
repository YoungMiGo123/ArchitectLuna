using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;
using LedgerService.Application.Features.Accounts.GetAllLedgerAccounts.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Accounts.GetAllLedgerAccounts;

[ApiController]
public sealed class GetAllLedgerAccountsController : ControllerBase
{
    [HttpGet("/api/accounts")]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllLedgerAccountsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllLedgerAccountsQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllLedgerAccountsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllLedgerAccountsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
