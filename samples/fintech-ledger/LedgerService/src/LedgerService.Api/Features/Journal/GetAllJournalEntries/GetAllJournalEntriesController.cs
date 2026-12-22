using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.GetAllJournalEntries;
using LedgerService.Application.Features.Journal.GetAllJournalEntries.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.GetAllJournalEntries;

[ApiController]
public sealed class GetAllJournalEntriesController : ControllerBase
{
    [HttpGet("/api/journal")]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllJournalEntriesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllJournalEntriesQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllJournalEntriesResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllJournalEntriesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
