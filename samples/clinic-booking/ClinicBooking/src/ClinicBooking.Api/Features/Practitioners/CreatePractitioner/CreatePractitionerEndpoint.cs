using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Practitioners.CreatePractitioner;
using ClinicBooking.Application.Features.Practitioners.CreatePractitioner.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Practitioners.CreatePractitioner;

public sealed class CreatePractitionerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/practitioners", async (CreatePractitionerRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/practitioners/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreatePractitionerResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
