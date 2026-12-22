using FluentValidation;

namespace TodoApi.Application.Features.Todos.CreateTodo;

public sealed class CreateTodoValidator : AbstractValidator<CreateTodoCommand>
{
    public CreateTodoValidator()
    {
        RuleFor(x => x.Title).NotEmpty();
    }
}
