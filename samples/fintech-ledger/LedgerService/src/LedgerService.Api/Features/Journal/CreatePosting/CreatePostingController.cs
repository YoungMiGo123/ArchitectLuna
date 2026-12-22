using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.CreatePosting;
using LedgerService.Application.Features.Journal.CreatePosting.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.CreatePosting;

[ApiController]
public sealed class CreatePostingController : ControllerBase
{
    [HttpPost("/api/journal/postings")]

    [ProducesResponseType(typeof(ApiResponse<CreatePostingResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreatePostingRequest request, IValidator<CreatePostingCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreatePostingResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/postings/{value.Id}", value => value.ToResponse());
    }

}
