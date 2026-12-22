
using ApprovalsService.Application.Features.Requests.GetApprovalRequestById.Contracts;


namespace ApprovalsService.Application.Features.Requests.GetApprovalRequestById;

public static class GetApprovalRequestByIdMappings
{


    public static GetApprovalRequestByIdResponse ToResponse(this GetApprovalRequestByIdResult result) =>
        new(result.Id, result.Title, result.RequestedBy, result.AmountCents, result.Status);

}
