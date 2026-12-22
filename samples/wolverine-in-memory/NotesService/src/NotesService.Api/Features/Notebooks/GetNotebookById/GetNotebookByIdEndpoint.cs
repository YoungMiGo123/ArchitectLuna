using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.GetNotebookById;
using NotesService.Application.Features.Notebooks.GetNotebookById.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.GetNotebookById;

public sealed class GetNotebookByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/notebooks/{id}", async (Guid id, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var result = await bus.InvokeAsync<Result<GetNotebookByIdResult>>(new GetNotebookByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetNotebookByIdResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
