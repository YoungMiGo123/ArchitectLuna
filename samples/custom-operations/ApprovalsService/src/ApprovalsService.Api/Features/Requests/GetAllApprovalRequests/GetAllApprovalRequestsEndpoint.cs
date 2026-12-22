using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.GetAllApprovalRequests;
using ApprovalsService.Application.Features.Requests.GetAllApprovalRequests.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.GetAllApprovalRequests;

public sealed class GetAllApprovalRequestsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/requests", async ([AsParameters] GetAllApprovalRequestsQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new ApprovalsService.Api.Responses.PagedResponse<GetAllApprovalRequestsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<ApprovalsService.Api.Responses.PagedResponse<GetAllApprovalRequestsResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
