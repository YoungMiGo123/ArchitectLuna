using FluentValidation;
using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.CreateNotebook;
using NotesService.Application.Features.Notebooks.CreateNotebook.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.CreateNotebook;

public sealed class CreateNotebookEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/notebooks", async (CreateNotebookRequest request, IValidator<CreateNotebookCommand> validator, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await bus.InvokeAsync<Result<CreateNotebookResult>>(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/notebooks/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateNotebookResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
