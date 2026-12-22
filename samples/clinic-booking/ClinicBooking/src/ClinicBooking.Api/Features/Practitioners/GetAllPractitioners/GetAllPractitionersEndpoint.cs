using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Practitioners.GetAllPractitioners;
using ClinicBooking.Application.Features.Practitioners.GetAllPractitioners.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Practitioners.GetAllPractitioners;

public sealed class GetAllPractitionersEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/practitioners", async ([AsParameters] GetAllPractitionersQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new ClinicBooking.Api.Responses.PagedResponse<GetAllPractitionersResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<ClinicBooking.Api.Responses.PagedResponse<GetAllPractitionersResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
