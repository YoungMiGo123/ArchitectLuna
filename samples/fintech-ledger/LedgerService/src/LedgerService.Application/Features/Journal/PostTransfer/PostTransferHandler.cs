
using LedgerService.Application.Common.Results;


namespace LedgerService.Application.Features.Journal.PostTransfer;

public static class PostTransferHandler
{
    public static async Task<Result<PostTransferResult>> Handle(PostTransferCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
