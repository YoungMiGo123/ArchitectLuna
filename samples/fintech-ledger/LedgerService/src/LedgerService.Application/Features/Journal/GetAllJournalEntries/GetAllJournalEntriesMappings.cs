
using LedgerService.Application.Features.Journal.GetAllJournalEntries.Contracts;


namespace LedgerService.Application.Features.Journal.GetAllJournalEntries;

public static class GetAllJournalEntriesMappings
{


    public static GetAllJournalEntriesResponse ToResponse(this GetAllJournalEntriesResult result) =>
        new(result.Id, result.Reference, result.BookedAt, result.Description);

}
