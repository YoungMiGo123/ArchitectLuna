
using ClinicBooking.Application.Features.Appointments.ListPatientAppointments.Contracts;


namespace ClinicBooking.Application.Features.Appointments.ListPatientAppointments;

public static class ListPatientAppointmentsMappings
{


    public static ListPatientAppointmentsResponse ToResponse(this ListPatientAppointmentsResult result) =>
        new(result.PatientId);

}
