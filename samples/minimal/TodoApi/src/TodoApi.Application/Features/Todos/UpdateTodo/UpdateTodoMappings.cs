
using TodoApi.Application.Features.Todos.UpdateTodo.Contracts;


namespace TodoApi.Application.Features.Todos.UpdateTodo;

public static class UpdateTodoMappings
{

    public static UpdateTodoCommand ToCommand(this UpdateTodoRequest request, Guid id) =>
        new(id, request.Title, request.Done);



    public static UpdateTodoResponse ToResponse(this UpdateTodoResult result) =>
        new(result.Id);

}
