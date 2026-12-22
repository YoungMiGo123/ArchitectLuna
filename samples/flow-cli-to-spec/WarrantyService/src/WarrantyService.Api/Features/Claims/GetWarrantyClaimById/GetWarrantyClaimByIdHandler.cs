
using WarrantyService.Common.Results;
using WarrantyService.Persistence;
using WarrantyService.Persistence.Entities;


namespace WarrantyService.Features.Claims.GetWarrantyClaimById;

public static class GetWarrantyClaimByIdHandler
{
    public static async Task<Result<GetWarrantyClaimByIdResult>> Handle(GetWarrantyClaimByIdQuery message, InMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<WarrantyClaim>(message.Id);
        if (entity is null)
        {
            return Result<GetWarrantyClaimByIdResult>.Failure(Error.NotFound($"WarrantyClaim '{message.Id}' was not found."));
        }

        return Result<GetWarrantyClaimByIdResult>.Success(new GetWarrantyClaimByIdResult(entity.Id, entity.ProductSerial, entity.PurchasedOn, entity.CustomerEmail, entity.ReportedFault));
        // </architect:region>
    }
}
