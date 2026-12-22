using FluentValidation;

namespace NotesService.Application.Features.Notebooks.CreateNotebook;

public sealed class CreateNotebookValidator : AbstractValidator<CreateNotebookCommand>
{
    public CreateNotebookValidator()
    {
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.OwnerId).NotEmpty();
    }
}
