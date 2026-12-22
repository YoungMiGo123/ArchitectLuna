
using ApprovalsService.Application.Features.Requests.ListPendingRequests.Contracts;


namespace ApprovalsService.Application.Features.Requests.ListPendingRequests;

public static class ListPendingRequestsMappings
{


    public static ListPendingRequestsResponse ToResponse(this ListPendingRequestsResult result) =>
        new(result.RequestedBy);

}
