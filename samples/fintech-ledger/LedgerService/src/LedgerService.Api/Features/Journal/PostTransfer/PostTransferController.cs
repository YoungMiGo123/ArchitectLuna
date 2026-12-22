using FluentValidation;
using LedgerService.Api.Responses;
using LedgerService.Api.Results;
using LedgerService.Application.Common.Results;
using LedgerService.Application.Features.Journal.PostTransfer;
using LedgerService.Application.Features.Journal.PostTransfer.Contracts;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace LedgerService.Api.Features.Journal.PostTransfer;

[ApiController]
public sealed class PostTransferController : ControllerBase
{
    [HttpPost("/api/journal/post-transfer")]

    [ProducesResponseType(typeof(ApiResponse<PostTransferResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(PostTransferRequest request, IValidator<PostTransferCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<PostTransferResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/journal/post-transfer/{value.Id}", value => value.ToResponse());
    }

}
