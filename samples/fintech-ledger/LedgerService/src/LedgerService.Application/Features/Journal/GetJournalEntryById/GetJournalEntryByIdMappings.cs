
using LedgerService.Application.Features.Journal.GetJournalEntryById.Contracts;


namespace LedgerService.Application.Features.Journal.GetJournalEntryById;

public static class GetJournalEntryByIdMappings
{


    public static GetJournalEntryByIdResponse ToResponse(this GetJournalEntryByIdResult result) =>
        new(result.Id, result.Reference, result.BookedAt, result.Description);

}
