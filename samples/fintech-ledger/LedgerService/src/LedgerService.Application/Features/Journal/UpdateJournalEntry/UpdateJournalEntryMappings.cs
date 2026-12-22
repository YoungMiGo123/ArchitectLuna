
using LedgerService.Application.Features.Journal.UpdateJournalEntry.Contracts;


namespace LedgerService.Application.Features.Journal.UpdateJournalEntry;

public static class UpdateJournalEntryMappings
{

    public static UpdateJournalEntryCommand ToCommand(this UpdateJournalEntryRequest request, Guid id) =>
        new(id, request.Reference, request.BookedAt, request.Description);



    public static UpdateJournalEntryResponse ToResponse(this UpdateJournalEntryResult result) =>
        new(result.Id);

}
