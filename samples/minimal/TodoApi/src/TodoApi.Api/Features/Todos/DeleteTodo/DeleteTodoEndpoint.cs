using FluentValidation;
using Mediator;
using TodoApi.Api.Common;
using TodoApi.Api.Responses;
using TodoApi.Api.Results;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Features.Todos.DeleteTodo;


namespace TodoApi.Api.Features.Todos.DeleteTodo;

public sealed class DeleteTodoEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/todos/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteTodoCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
