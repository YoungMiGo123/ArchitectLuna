using FluentValidation;
using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.UpdateNotebook;
using NotesService.Application.Features.Notebooks.UpdateNotebook.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.UpdateNotebook;

public sealed class UpdateNotebookEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/notebooks/{id}", async (Guid id, UpdateNotebookRequest request, IValidator<UpdateNotebookCommand> validator, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await bus.InvokeAsync<Result<UpdateNotebookResult>>(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateNotebookResponse>>(StatusCodes.Status200OK)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
