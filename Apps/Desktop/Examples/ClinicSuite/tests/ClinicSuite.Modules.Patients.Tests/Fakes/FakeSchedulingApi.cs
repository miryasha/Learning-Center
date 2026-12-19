using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Modules.Patients.Tests.Fakes;

/// <summary>Only what the patient chart uses: a patient's appointments. The rest is not this module's business.</summary>
public sealed class FakeSchedulingApi : ISchedulingApi
{
    public List<AppointmentDto> Appointments { get; } = [];

    public AppointmentDto AddAppointment(int patientId, DateTime startUtc, AppointmentStatus status = AppointmentStatus.Booked)
    {
        var appointment = new AppointmentDto(Appointments.Count + 1, patientId, "Ana Lopez", 1, "Dr. Amara Okafor", 1, "Room 1",
                                             startUtc, startUtc.AddMinutes(30), "Check-up", status);
        Appointments.Add(appointment);
        return appointment;
    }

    public Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default)
    {
        IReadOnlyList<AppointmentDto> found = Appointments.Where(a => a.PatientId == patientId).ToList();
        return Task.FromResult(found);
    }

    public Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public Task CompleteAsync(int appointmentId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task CancelAsync(int appointmentId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default) => throw new NotSupportedException();
}
