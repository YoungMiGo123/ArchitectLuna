using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.DeleteNote;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.DeleteNote;

public sealed class DeleteNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/notebooks/notes/{id}", async (Guid id, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var result = await bus.InvokeAsync<Result<DeleteNoteResult>>(new DeleteNoteCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)


            .ProducesProblem(StatusCodes.Status400BadRequest)

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
