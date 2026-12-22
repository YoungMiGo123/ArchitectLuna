using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.GetAllPostings;
using LedgerService.Application.Features.Journal.GetAllPostings.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.GetAllPostings;

[ApiController]
public sealed class GetAllPostingsController : ControllerBase
{
    [HttpGet("/api/journal/postings")]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllPostingsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllPostingsQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllPostingsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllPostingsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
