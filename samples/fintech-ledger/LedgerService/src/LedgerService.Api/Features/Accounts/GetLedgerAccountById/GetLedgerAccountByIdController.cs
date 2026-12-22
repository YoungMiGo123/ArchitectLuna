using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.GetLedgerAccountById;
using LedgerService.Application.Features.Accounts.GetLedgerAccountById.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Accounts.GetLedgerAccountById;

[ApiController]
public sealed class GetLedgerAccountByIdController : ControllerBase
{
    [HttpGet("/api/accounts/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetLedgerAccountByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetLedgerAccountByIdResult>>(new GetLedgerAccountByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
