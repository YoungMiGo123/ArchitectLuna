
using ApprovalsService.Application.Features.Requests.ApproveRequest.Contracts;


namespace ApprovalsService.Application.Features.Requests.ApproveRequest;

public static class ApproveRequestMappings
{

    public static ApproveRequestCommand ToCommand(this ApproveRequestRequest request, Guid id) =>
        new(id, request.ApprovedBy, request.Comment);



    public static ApproveRequestResponse ToResponse(this ApproveRequestResult result) =>
        new(result.Id);

}
