
using LedgerService.Application.Features.Journal.GetPostingById.Contracts;


namespace LedgerService.Application.Features.Journal.GetPostingById;

public static class GetPostingByIdMappings
{


    public static GetPostingByIdResponse ToResponse(this GetPostingByIdResult result) =>
        new(result.Id, result.JournalEntryId, result.AccountId, result.DebitCents, result.CreditCents);

}
