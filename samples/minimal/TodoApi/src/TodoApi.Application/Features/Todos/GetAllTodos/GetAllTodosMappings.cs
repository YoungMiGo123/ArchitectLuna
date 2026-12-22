
using TodoApi.Application.Features.Todos.GetAllTodos.Contracts;


namespace TodoApi.Application.Features.Todos.GetAllTodos;

public static class GetAllTodosMappings
{


    public static GetAllTodosResponse ToResponse(this GetAllTodosResult result) =>
        new(result.Id, result.Title, result.Done);

}
