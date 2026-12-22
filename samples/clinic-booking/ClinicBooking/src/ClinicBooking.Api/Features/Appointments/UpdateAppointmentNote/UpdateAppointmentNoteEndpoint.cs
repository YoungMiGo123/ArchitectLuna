using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;
using ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.UpdateAppointmentNote;

public sealed class UpdateAppointmentNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/appointments/appointment-notes/{id}", async (Guid id, UpdateAppointmentNoteRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateAppointmentNoteResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
