
using LedgerService.Application.Features.Journal.ReverseEntry.Contracts;


namespace LedgerService.Application.Features.Journal.ReverseEntry;

public static class ReverseEntryMappings
{

    public static ReverseEntryCommand ToCommand(this ReverseEntryRequest request, Guid id) =>
        new(id, request.Reason);



    public static ReverseEntryResponse ToResponse(this ReverseEntryResult result) =>
        new(result.Id);

}
