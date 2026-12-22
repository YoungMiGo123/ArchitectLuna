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

        app.MapPut("/api/notebooks/{id}", async (Guid id, UpdateNotebookRequest request, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await bus.InvokeAsync<Result<UpdateNotebookResult>>(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateNotebookResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
