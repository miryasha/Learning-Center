using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Api.Features.Scheduling;

public interface IAppointmentsService
{
    Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default);
    Task<AppointmentDto?> FindAsync(int id, CancellationToken ct = default);

    /// <summary>Books it. Throws BusinessRuleException when the doctor or the room is already booked at that time.</summary>
    Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default);

    /// <summary>False when there is no such appointment.</summary>
    Task<bool> CompleteAsync(int id, CancellationToken ct = default);

    /// <summary>False when there is no such appointment.</summary>
    Task<bool> CancelAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default);
}
