
using LedgerService.Application.Features.Journal.UpdatePosting.Contracts;


namespace LedgerService.Application.Features.Journal.UpdatePosting;

public static class UpdatePostingMappings
{

    public static UpdatePostingCommand ToCommand(this UpdatePostingRequest request, Guid id) =>
        new(id, request.JournalEntryId, request.AccountId, request.DebitCents, request.CreditCents);



    public static UpdatePostingResponse ToResponse(this UpdatePostingResult result) =>
        new(result.Id);

}
