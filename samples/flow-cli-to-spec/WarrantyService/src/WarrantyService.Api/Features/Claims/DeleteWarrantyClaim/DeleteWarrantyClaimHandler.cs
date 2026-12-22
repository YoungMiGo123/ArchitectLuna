
using WarrantyService.Common.Results;
using WarrantyService.Persistence;
using WarrantyService.Persistence.Entities;


namespace WarrantyService.Features.Claims.DeleteWarrantyClaim;

public static class DeleteWarrantyClaimHandler
{
    public static async Task<Result<DeleteWarrantyClaimResult>> Handle(DeleteWarrantyClaimCommand message, InMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<WarrantyClaim>(message.Id);
        if (entity is null)
        {
            return Result<DeleteWarrantyClaimResult>.Failure(Error.NotFound($"WarrantyClaim '{message.Id}' was not found."));
        }

        store.Remove<WarrantyClaim>(message.Id);
        return Result<DeleteWarrantyClaimResult>.Success(new DeleteWarrantyClaimResult(message.Id));
        // </architect:region>
    }
}
