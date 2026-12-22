
using ClinicBooking.Application.Features.Appointments.CreateAppointmentNote.Contracts;


namespace ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;

public static class CreateAppointmentNoteMappings
{

    public static CreateAppointmentNoteCommand ToCommand(this CreateAppointmentNoteRequest request) =>
        new(request.AppointmentId, request.AuthorId, request.Text);



    public static CreateAppointmentNoteResponse ToResponse(this CreateAppointmentNoteResult result) =>
        new(result.Id);

}
