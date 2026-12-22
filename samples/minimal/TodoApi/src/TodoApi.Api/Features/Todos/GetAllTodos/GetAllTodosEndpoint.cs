using Mediator;
using TodoApi.Api.Common;
using TodoApi.Api.Responses;
using TodoApi.Api.Results;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Features.Todos.GetAllTodos;
using TodoApi.Application.Features.Todos.GetAllTodos.Contracts;


namespace TodoApi.Api.Features.Todos.GetAllTodos;

public sealed class GetAllTodosEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/todos", async ([AsParameters] GetAllTodosQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new TodoApi.Api.Responses.PagedResponse<GetAllTodosResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<TodoApi.Api.Responses.PagedResponse<GetAllTodosResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
