using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.UpdatePosting;
using LedgerService.Application.Features.Journal.UpdatePosting.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.UpdatePosting;

[ApiController]
public sealed class UpdatePostingController : ControllerBase
{
    [HttpPut("/api/journal/postings/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdatePostingResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdatePostingRequest request, IValidator<UpdatePostingCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<UpdatePostingResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
