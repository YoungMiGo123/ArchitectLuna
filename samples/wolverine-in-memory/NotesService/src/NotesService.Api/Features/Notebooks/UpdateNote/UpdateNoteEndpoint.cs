using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.UpdateNote;
using NotesService.Application.Features.Notebooks.UpdateNote.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.UpdateNote;

public sealed class UpdateNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/notebooks/notes/{id}", async (Guid id, UpdateNoteRequest request, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await bus.InvokeAsync<Result<UpdateNoteResult>>(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateNoteResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
