using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Practitioners.DeletePractitioner;
using FluentValidation;
using Mediator;


namespace ClinicBooking.Api.Features.Practitioners.DeletePractitioner;

public sealed class DeletePractitionerEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/practitioners/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeletePractitionerCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
