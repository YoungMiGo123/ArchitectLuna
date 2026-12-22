using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.CreateJournalEntry;
using LedgerService.Application.Features.Journal.CreateJournalEntry.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.CreateJournalEntry;

[ApiController]
public sealed class CreateJournalEntryController : ControllerBase
{
    [HttpPost("/api/journal")]

    [ProducesResponseType(typeof(ApiResponse<CreateJournalEntryResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateJournalEntryRequest request, IValidator<CreateJournalEntryCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreateJournalEntryResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/{value.Id}", value => value.ToResponse());
    }

}
