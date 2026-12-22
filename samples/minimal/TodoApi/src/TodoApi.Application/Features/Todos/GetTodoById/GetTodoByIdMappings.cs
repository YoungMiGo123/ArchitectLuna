
using TodoApi.Application.Features.Todos.GetTodoById.Contracts;


namespace TodoApi.Application.Features.Todos.GetTodoById;

public static class GetTodoByIdMappings
{


    public static GetTodoByIdResponse ToResponse(this GetTodoByIdResult result) =>
        new(result.Id, result.Title, result.Done);

}
