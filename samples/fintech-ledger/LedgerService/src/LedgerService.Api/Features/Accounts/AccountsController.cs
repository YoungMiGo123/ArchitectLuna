using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Accounts.CloseAccount;
using LedgerService.Application.Features.Accounts.CloseAccount.Contracts;
using LedgerService.Application.Features.Accounts.CreateLedgerAccount;
using LedgerService.Application.Features.Accounts.CreateLedgerAccount.Contracts;
using LedgerService.Application.Features.Accounts.DeleteLedgerAccount;
using LedgerService.Application.Features.Accounts.GetAccountBalance;
using LedgerService.Application.Features.Accounts.GetAccountBalance.Contracts;
using LedgerService.Application.Features.Accounts.GetAllLedgerAccounts;
using LedgerService.Application.Features.Accounts.GetAllLedgerAccounts.Contracts;
using LedgerService.Application.Features.Accounts.GetLedgerAccountById;
using LedgerService.Application.Features.Accounts.GetLedgerAccountById.Contracts;
using LedgerService.Application.Features.Accounts.UpdateLedgerAccount;
using LedgerService.Application.Features.Accounts.UpdateLedgerAccount.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace LedgerService.Api.Features.Accounts;

/// <summary>
/// Every command and query of this feature, under /api/accounts. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AccountsController(IMessageBus bus) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateLedgerAccountResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateLedgerAccount(CreateLedgerAccountRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<CreateLedgerAccountResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/accounts/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateLedgerAccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateLedgerAccount(Guid id, UpdateLedgerAccountRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<UpdateLedgerAccountResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteLedgerAccount(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteLedgerAccountResult>>(new DeleteLedgerAccountCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPut("{id}/close-account")]
    [ProducesResponseType(typeof(ApiResponse<CloseAccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CloseAccount(Guid id, CloseAccountRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<CloseAccountResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetLedgerAccountByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetLedgerAccountById(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetLedgerAccountByIdResult>>(new GetLedgerAccountByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllLedgerAccountsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllLedgerAccounts([FromQuery] GetAllLedgerAccountsQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllLedgerAccountsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllLedgerAccountsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("get-account-balance")]
    [ProducesResponseType(typeof(ApiResponse<GetAccountBalanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAccountBalance([FromQuery] GetAccountBalanceQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetAccountBalanceResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
