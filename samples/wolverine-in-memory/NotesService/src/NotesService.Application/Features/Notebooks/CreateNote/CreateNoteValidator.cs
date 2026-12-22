using FluentValidation;

namespace NotesService.Application.Features.Notebooks.CreateNote;

public sealed class CreateNoteValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteValidator()
    {
        RuleFor(x => x.NotebookId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
    }
}
