using Mediator;
using SupportDesk.Common;
using SupportDesk.Common.Results;
using SupportDesk.Features.Agents.GetAgentById;
using SupportDesk.Features.Agents.GetAgentById.Contracts;
using SupportDesk.Responses;
using SupportDesk.Results;


namespace SupportDesk.Features.Agents.GetAgentById;

public sealed class GetAgentByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/agents/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAgentByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetAgentByIdResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
