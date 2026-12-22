
using LedgerService.Application.Features.Journal.CreatePosting.Contracts;


namespace LedgerService.Application.Features.Journal.CreatePosting;

public static class CreatePostingMappings
{

    public static CreatePostingCommand ToCommand(this CreatePostingRequest request) =>
        new(request.JournalEntryId, request.AccountId, request.DebitCents, request.CreditCents);



    public static CreatePostingResponse ToResponse(this CreatePostingResult result) =>
        new(result.Id);

}
