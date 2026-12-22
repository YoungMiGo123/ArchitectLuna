
using ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote.Contracts;


namespace ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;

public static class UpdateAppointmentNoteMappings
{

    public static UpdateAppointmentNoteCommand ToCommand(this UpdateAppointmentNoteRequest request, Guid id) =>
        new(id, request.AppointmentId, request.AuthorId, request.Text);



    public static UpdateAppointmentNoteResponse ToResponse(this UpdateAppointmentNoteResult result) =>
        new(result.Id);

}
