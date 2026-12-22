
using LedgerService.Application.Features.Journal.CreateJournalEntry.Contracts;


namespace LedgerService.Application.Features.Journal.CreateJournalEntry;

public static class CreateJournalEntryMappings
{

    public static CreateJournalEntryCommand ToCommand(this CreateJournalEntryRequest request) =>
        new(request.Reference, request.BookedAt, request.Description);



    public static CreateJournalEntryResponse ToResponse(this CreateJournalEntryResult result) =>
        new(result.Id);

}
