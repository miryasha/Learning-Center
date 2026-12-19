using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.ApiClient;

/// <summary>The Scheduling endpoints. Every method throws <see cref="ApiException"/> with a message for the user.</summary>
public interface ISchedulingApi
{
    Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default);
    Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default);
    Task CompleteAsync(int appointmentId, CancellationToken ct = default);
    Task CancelAsync(int appointmentId, CancellationToken ct = default);
    Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default);
}
