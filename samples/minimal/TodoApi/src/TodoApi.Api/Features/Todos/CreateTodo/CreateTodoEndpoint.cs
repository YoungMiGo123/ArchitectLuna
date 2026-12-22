using FluentValidation;
using Mediator;
using TodoApi.Api.Common;
using TodoApi.Api.Responses;
using TodoApi.Api.Results;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Features.Todos.CreateTodo;
using TodoApi.Application.Features.Todos.CreateTodo.Contracts;


namespace TodoApi.Api.Features.Todos.CreateTodo;

public sealed class CreateTodoEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/todos", async (CreateTodoRequest request, IValidator<CreateTodoCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/todos/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateTodoResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
