using FluentValidation;

namespace NotesService.Application.Features.Notebooks.UpdateNote;

public sealed class UpdateNoteValidator : AbstractValidator<UpdateNoteCommand>
{
    public UpdateNoteValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.NotebookId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
    }
}
