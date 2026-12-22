using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.CancelAppointment;
using ClinicBooking.Application.Features.Appointments.CancelAppointment.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.CancelAppointment;

public sealed class CancelAppointmentEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/appointments/{id}/cancel-appointment", async (Guid id, CancelAppointmentRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<CancelAppointmentResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
