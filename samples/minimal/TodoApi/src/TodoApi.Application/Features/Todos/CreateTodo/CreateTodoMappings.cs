
using TodoApi.Application.Features.Todos.CreateTodo.Contracts;


namespace TodoApi.Application.Features.Todos.CreateTodo;

public static class CreateTodoMappings
{

    public static CreateTodoCommand ToCommand(this CreateTodoRequest request) =>
        new(request.Title, request.Done);



    public static CreateTodoResponse ToResponse(this CreateTodoResult result) =>
        new(result.Id);

}
