
using WarrantyService.Common.Results;
using WarrantyService.Persistence;
using WarrantyService.Persistence.Entities;


namespace WarrantyService.Features.Claims.UpdateWarrantyClaim;

public static class UpdateWarrantyClaimHandler
{
    public static async Task<Result<UpdateWarrantyClaimResult>> Handle(UpdateWarrantyClaimCommand message, InMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<WarrantyClaim>(message.Id);
        if (entity is null)
        {
            return Result<UpdateWarrantyClaimResult>.Failure(Error.NotFound($"WarrantyClaim '{message.Id}' was not found."));
        }

        entity.ProductSerial = message.ProductSerial;
        entity.PurchasedOn = message.PurchasedOn;
        entity.CustomerEmail = message.CustomerEmail;
        entity.ReportedFault = message.ReportedFault;
        store.Save(entity.Id, entity);
        return Result<UpdateWarrantyClaimResult>.Success(new UpdateWarrantyClaimResult(entity.Id));
        // </architect:region>
    }
}
