
using LedgerService.Application.Common.Results;


namespace LedgerService.Application.Features.Journal.ReverseEntry;

public static class ReverseEntryHandler
{
    public static async Task<Result<ReverseEntryResult>> Handle(ReverseEntryCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
