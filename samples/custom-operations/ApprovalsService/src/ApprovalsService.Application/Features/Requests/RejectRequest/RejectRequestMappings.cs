
using ApprovalsService.Application.Features.Requests.RejectRequest.Contracts;


namespace ApprovalsService.Application.Features.Requests.RejectRequest;

public static class RejectRequestMappings
{

    public static RejectRequestCommand ToCommand(this RejectRequestRequest request, Guid id) =>
        new(id, request.RejectedBy, request.Reason);



    public static RejectRequestResponse ToResponse(this RejectRequestResult result) =>
        new(result.Id);

}
