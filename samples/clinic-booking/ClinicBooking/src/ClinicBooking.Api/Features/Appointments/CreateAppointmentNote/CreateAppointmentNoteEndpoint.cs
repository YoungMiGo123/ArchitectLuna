using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;
using ClinicBooking.Application.Features.Appointments.CreateAppointmentNote.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.CreateAppointmentNote;

public sealed class CreateAppointmentNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/appointments/appointment-notes", async (CreateAppointmentNoteRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/appointments/appointment-notes/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateAppointmentNoteResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
