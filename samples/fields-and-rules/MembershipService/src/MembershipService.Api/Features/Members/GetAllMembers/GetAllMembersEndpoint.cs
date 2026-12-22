using Mediator;
using MembershipService.Common;
using MembershipService.Common.Results;
using MembershipService.Features.Members.GetAllMembers;
using MembershipService.Features.Members.GetAllMembers.Contracts;
using MembershipService.Responses;
using MembershipService.Results;


namespace MembershipService.Features.Members.GetAllMembers;

public sealed class GetAllMembersEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/members", async ([AsParameters] GetAllMembersQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new MembershipService.Responses.PagedResponse<GetAllMembersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<MembershipService.Responses.PagedResponse<GetAllMembersResponse>>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
