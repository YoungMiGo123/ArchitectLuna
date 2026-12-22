using FluentValidation;

namespace NotesService.Application.Features.Notebooks.UpdateNotebook;

public sealed class UpdateNotebookValidator : AbstractValidator<UpdateNotebookCommand>
{
    public UpdateNotebookValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.OwnerId).NotEmpty();
    }
}
