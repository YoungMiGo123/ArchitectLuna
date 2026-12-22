
using ApprovalsService.Application.Features.Requests.GetAllApprovalRequests.Contracts;


namespace ApprovalsService.Application.Features.Requests.GetAllApprovalRequests;

public static class GetAllApprovalRequestsMappings
{


    public static GetAllApprovalRequestsResponse ToResponse(this GetAllApprovalRequestsResult result) =>
        new(result.Id, result.Title, result.RequestedBy, result.AmountCents, result.Status);

}
