
using ApprovalsService.Application.Features.Requests.CreateApprovalRequest.Contracts;


namespace ApprovalsService.Application.Features.Requests.CreateApprovalRequest;

public static class CreateApprovalRequestMappings
{

    public static CreateApprovalRequestCommand ToCommand(this CreateApprovalRequestRequest request) =>
        new(request.Title, request.RequestedBy, request.AmountCents, request.Status);



    public static CreateApprovalRequestResponse ToResponse(this CreateApprovalRequestResult result) =>
        new(result.Id);

}
