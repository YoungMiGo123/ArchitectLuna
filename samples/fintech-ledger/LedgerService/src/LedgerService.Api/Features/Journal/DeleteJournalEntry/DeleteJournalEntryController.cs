using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.DeleteJournalEntry;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.DeleteJournalEntry;

[ApiController]
public sealed class DeleteJournalEntryController : ControllerBase
{
    [HttpDelete("/api/journal/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteJournalEntryResult>>(new DeleteJournalEntryCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
