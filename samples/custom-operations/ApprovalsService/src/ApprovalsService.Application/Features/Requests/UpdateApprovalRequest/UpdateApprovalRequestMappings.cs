
using ApprovalsService.Application.Features.Requests.UpdateApprovalRequest.Contracts;


namespace ApprovalsService.Application.Features.Requests.UpdateApprovalRequest;

public static class UpdateApprovalRequestMappings
{

    public static UpdateApprovalRequestCommand ToCommand(this UpdateApprovalRequestRequest request, Guid id) =>
        new(id, request.Title, request.RequestedBy, request.AmountCents, request.Status);



    public static UpdateApprovalRequestResponse ToResponse(this UpdateApprovalRequestResult result) =>
        new(result.Id);

}
