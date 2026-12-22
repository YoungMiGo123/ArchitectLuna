
using ApprovalsService.Application.Features.Requests.SubmitRequest.Contracts;


namespace ApprovalsService.Application.Features.Requests.SubmitRequest;

public static class SubmitRequestMappings
{

    public static SubmitRequestCommand ToCommand(this SubmitRequestRequest request) =>
        new(request.Title, request.RequestedBy, request.AmountCents);



    public static SubmitRequestResponse ToResponse(this SubmitRequestResult result) =>
        new(result.Id);

}
