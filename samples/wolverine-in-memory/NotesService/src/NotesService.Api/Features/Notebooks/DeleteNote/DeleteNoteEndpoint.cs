using FluentValidation;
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

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
