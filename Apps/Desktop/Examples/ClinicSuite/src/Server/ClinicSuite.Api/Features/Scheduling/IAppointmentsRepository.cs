using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Api.Features.Scheduling;

public interface IAppointmentsRepository
{
    Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default);
    Task<AppointmentDto?> FindAsync(int id, CancellationToken ct = default);
    Task<Appointment?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> PatientExistsAsync(int patientId, CancellationToken ct = default);
    Task<Doctor?> FindDoctorAsync(int id, CancellationToken ct = default);
    Task<Room?> FindRoomAsync(int id, CancellationToken ct = default);

    /// <summary>Checks the doctor and the room are free, then saves, as one step (no one can book in between).</summary>
    Task<BookingResult> AddIfFreeAsync(Appointment appointment, CancellationToken ct = default);

    Task SaveAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default);
}
