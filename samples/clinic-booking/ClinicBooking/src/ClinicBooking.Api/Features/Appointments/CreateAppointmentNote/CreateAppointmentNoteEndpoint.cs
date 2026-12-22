using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;
using ClinicBooking.Application.Features.Appointments.CreateAppointmentNote.Contracts;
using FluentValidation;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.CreateAppointmentNote;

public sealed class CreateAppointmentNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/appointments/appointment-notes", async (CreateAppointmentNoteRequest request, IValidator<CreateAppointmentNoteCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/appointments/appointment-notes/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateAppointmentNoteResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
