using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.GetAllNotes;
using NotesService.Application.Features.Notebooks.GetAllNotes.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.GetAllNotes;

public sealed class GetAllNotesEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/notebooks/notes", async ([AsParameters] GetAllNotesQuery query, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var result = await bus.InvokeAsync<Result<PagedResult<GetAllNotesResult>>>(query, cancellationToken);
            return result.ToOkResponse(value => new NotesService.Api.Responses.PagedResponse<GetAllNotesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<NotesService.Api.Responses.PagedResponse<GetAllNotesResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
