using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.CreateJournalEntry;
using LedgerService.Application.Features.Journal.CreateJournalEntry.Contracts;
using LedgerService.Application.Features.Journal.CreatePosting;
using LedgerService.Application.Features.Journal.CreatePosting.Contracts;
using LedgerService.Application.Features.Journal.DeleteJournalEntry;
using LedgerService.Application.Features.Journal.DeletePosting;
using LedgerService.Application.Features.Journal.GetAllJournalEntries;
using LedgerService.Application.Features.Journal.GetAllJournalEntries.Contracts;
using LedgerService.Application.Features.Journal.GetAllPostings;
using LedgerService.Application.Features.Journal.GetAllPostings.Contracts;
using LedgerService.Application.Features.Journal.GetJournalEntryById;
using LedgerService.Application.Features.Journal.GetJournalEntryById.Contracts;
using LedgerService.Application.Features.Journal.GetPostingById;
using LedgerService.Application.Features.Journal.GetPostingById.Contracts;
using LedgerService.Application.Features.Journal.GetTrialBalance;
using LedgerService.Application.Features.Journal.GetTrialBalance.Contracts;
using LedgerService.Application.Features.Journal.PostTransfer;
using LedgerService.Application.Features.Journal.PostTransfer.Contracts;
using LedgerService.Application.Features.Journal.ReverseEntry;
using LedgerService.Application.Features.Journal.ReverseEntry.Contracts;
using LedgerService.Application.Features.Journal.UpdateJournalEntry;
using LedgerService.Application.Features.Journal.UpdateJournalEntry.Contracts;
using LedgerService.Application.Features.Journal.UpdatePosting;
using LedgerService.Application.Features.Journal.UpdatePosting.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;

namespace LedgerService.Api.Features.Journal;

/// <summary>
/// Every command and query of this feature, under /api/journal. Validation runs in the
/// dispatcher pipeline and failures come back as RFC 7807 Problem Details (400).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class JournalController(IMessageBus bus) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateJournalEntryResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateJournalEntry(CreateJournalEntryRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<CreateJournalEntryResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdateJournalEntryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateJournalEntry(Guid id, UpdateJournalEntryRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<UpdateJournalEntryResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteJournalEntry(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteJournalEntryResult>>(new DeleteJournalEntryCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPost("postings")]
    [ProducesResponseType(typeof(ApiResponse<CreatePostingResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreatePosting(CreatePostingRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<CreatePostingResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/postings/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("postings/{id}")]
    [ProducesResponseType(typeof(ApiResponse<UpdatePostingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdatePosting(Guid id, UpdatePostingRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<UpdatePostingResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpDelete("postings/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeletePosting(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeletePostingResult>>(new DeletePostingCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

    [HttpPost("post-transfer")]
    [ProducesResponseType(typeof(ApiResponse<PostTransferResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PostTransfer(PostTransferRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await bus.InvokeAsync<Result<PostTransferResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/post-transfer/{value.Id}", value => value.ToResponse());
    }

    [HttpPut("{id}/reverse-entry")]
    [ProducesResponseType(typeof(ApiResponse<ReverseEntryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ReverseEntry(Guid id, ReverseEntryRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var result = await bus.InvokeAsync<Result<ReverseEntryResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetJournalEntryByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetJournalEntryById(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetJournalEntryByIdResult>>(new GetJournalEntryByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllJournalEntriesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllJournalEntries([FromQuery] GetAllJournalEntriesQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllJournalEntriesResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllJournalEntriesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("postings/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetPostingByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPostingById(Guid id, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetPostingByIdResult>>(new GetPostingByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

    [HttpGet("postings")]
    [ProducesResponseType(typeof(ApiResponse<LedgerService.Api.Responses.PagedResponse<GetAllPostingsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAllPostings([FromQuery] GetAllPostingsQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllPostingsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new LedgerService.Api.Responses.PagedResponse<GetAllPostingsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

    [HttpGet("get-trial-balance")]
    [ProducesResponseType(typeof(ApiResponse<GetTrialBalanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetTrialBalance([FromQuery] GetTrialBalanceQuery query, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetTrialBalanceResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }
}
