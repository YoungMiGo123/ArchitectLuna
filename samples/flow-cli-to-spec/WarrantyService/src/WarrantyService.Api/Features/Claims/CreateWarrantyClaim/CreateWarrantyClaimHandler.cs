
using WarrantyService.Common.Results;
using WarrantyService.Persistence;
using WarrantyService.Persistence.Entities;


namespace WarrantyService.Features.Claims.CreateWarrantyClaim;

public static class CreateWarrantyClaimHandler
{
    public static async Task<Result<CreateWarrantyClaimResult>> Handle(CreateWarrantyClaimCommand message, InMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new WarrantyClaim
        {
            Id = Guid.NewGuid(),
            ProductSerial = message.ProductSerial,
            PurchasedOn = message.PurchasedOn,
            CustomerEmail = message.CustomerEmail,
            ReportedFault = message.ReportedFault,
        };
        store.Save(entity.Id, entity);
        return Result<CreateWarrantyClaimResult>.Success(new CreateWarrantyClaimResult(entity.Id));
        // </architect:region>
    }
}
