using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.CreateNote;
using NotesService.Application.Features.Notebooks.CreateNote.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.CreateNote;

public sealed class CreateNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/notebooks/notes", async (CreateNoteRequest request, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await bus.InvokeAsync<Result<CreateNoteResult>>(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/notebooks/notes/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateNoteResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
