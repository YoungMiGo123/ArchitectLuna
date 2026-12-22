using FluentValidation;
using Mediator;
using TodoApi.Api.Common;
using TodoApi.Api.Responses;
using TodoApi.Api.Results;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Features.Todos.UpdateTodo;
using TodoApi.Application.Features.Todos.UpdateTodo.Contracts;


namespace TodoApi.Api.Features.Todos.UpdateTodo;

public sealed class UpdateTodoEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/todos/{id}", async (Guid id, UpdateTodoRequest request, IValidator<UpdateTodoCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateTodoResponse>>(StatusCodes.Status200OK)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
