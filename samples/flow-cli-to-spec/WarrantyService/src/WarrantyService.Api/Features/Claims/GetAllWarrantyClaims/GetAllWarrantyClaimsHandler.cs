
using WarrantyService.Common.Results;
using WarrantyService.Persistence;
using WarrantyService.Persistence.Entities;


namespace WarrantyService.Features.Claims.GetAllWarrantyClaims;

public static class GetAllWarrantyClaimsHandler
{
    public static async Task<Result<PagedResult<GetAllWarrantyClaimsResult>>> Handle(GetAllWarrantyClaimsQuery message, InMemoryStore store, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<WarrantyClaim>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllWarrantyClaimsResult(entity.Id, entity.ProductSerial, entity.PurchasedOn, entity.CustomerEmail, entity.ReportedFault)).ToList();
        return Result<PagedResult<GetAllWarrantyClaimsResult>>.Success(new PagedResult<GetAllWarrantyClaimsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
