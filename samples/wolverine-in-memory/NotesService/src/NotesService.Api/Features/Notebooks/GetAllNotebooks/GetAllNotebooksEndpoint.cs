using NotesService.Api.Common;
using NotesService.Api.Responses;
using NotesService.Api.Results;
using NotesService.Application.Common.Results;
using NotesService.Application.Features.Notebooks.GetAllNotebooks;
using NotesService.Application.Features.Notebooks.GetAllNotebooks.Contracts;
using Wolverine;


namespace NotesService.Api.Features.Notebooks.GetAllNotebooks;

public sealed class GetAllNotebooksEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/notebooks", async ([AsParameters] GetAllNotebooksQuery query, IMessageBus bus, CancellationToken cancellationToken) =>
        {
            var result = await bus.InvokeAsync<Result<PagedResult<GetAllNotebooksResult>>>(query, cancellationToken);
            return result.ToOkResponse(value => new NotesService.Api.Responses.PagedResponse<GetAllNotebooksResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<NotesService.Api.Responses.PagedResponse<GetAllNotebooksResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
