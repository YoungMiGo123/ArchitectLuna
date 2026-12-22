
using ApprovalsService.Application.Features.Requests.GetRequestHistory.Contracts;


namespace ApprovalsService.Application.Features.Requests.GetRequestHistory;

public static class GetRequestHistoryMappings
{


    public static GetRequestHistoryResponse ToResponse(this GetRequestHistoryResult result) =>
        new(result.Id);

}
