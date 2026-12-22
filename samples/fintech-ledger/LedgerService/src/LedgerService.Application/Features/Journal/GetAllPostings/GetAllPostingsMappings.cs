
using LedgerService.Application.Features.Journal.GetAllPostings.Contracts;


namespace LedgerService.Application.Features.Journal.GetAllPostings;

public static class GetAllPostingsMappings
{


    public static GetAllPostingsResponse ToResponse(this GetAllPostingsResult result) =>
        new(result.Id, result.JournalEntryId, result.AccountId, result.DebitCents, result.CreditCents);

}
