using ClinicSuite.Api.Common;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Domain;
using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Api.Features.Scheduling;

/// <summary>The scheduling rules: no double-booking of a room or a doctor. The entity checks its own times.</summary>
public sealed class AppointmentsService(IAppointmentsRepository appointments) : IAppointmentsService
{
    public Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        appointments.ListAsync(fromUtc, toUtc, ct);

    public Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default) =>
        appointments.ListForPatientAsync(patientId, ct);

    public Task<AppointmentDto?> FindAsync(int id, CancellationToken ct = default) => appointments.FindAsync(id, ct);

    public async Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!await appointments.PatientExistsAsync(request.PatientId, ct))
        {
            throw new BusinessRuleException("Choose a patient who is registered.");
        }
        var doctor = await appointments.FindDoctorAsync(request.DoctorId, ct)
            ?? throw new BusinessRuleException("Choose one of the clinic's doctors.");
        var room = await appointments.FindRoomAsync(request.RoomId, ct)
            ?? throw new BusinessRuleException("Choose one of the clinic's rooms.");

        var startUtc = UtcTime.Normalize(request.StartUtc);
        var appointment = Appointment.Book(
            request.PatientId, doctor.Id, room.Id, startUtc, startUtc.AddMinutes(request.Minutes), request.Reason ?? "");

        var result = await appointments.AddIfFreeAsync(appointment, ct);
        return result switch
        {
            BookingResult.DoctorBusy => throw new BusinessRuleException(
                $"{doctor.Name} already has an appointment at that time. Choose another time or another doctor."),
            BookingResult.RoomBusy => throw new BusinessRuleException(
                $"{room.Name} is already booked at that time. Choose another room or another time."),
            _ => await appointments.FindAsync(appointment.Id, ct)
                ?? throw new InvalidOperationException("The appointment was saved but cannot be read back."),
        };
    }

    public async Task<bool> CompleteAsync(int id, CancellationToken ct = default)
    {
        var appointment = await appointments.GetAsync(id, ct);
        if (appointment is null)
        {
            return false;
        }
        appointment.Complete();
        await appointments.SaveAsync(ct);
        return true;
    }

    public async Task<bool> CancelAsync(int id, CancellationToken ct = default)
    {
        var appointment = await appointments.GetAsync(id, ct);
        if (appointment is null)
        {
            return false;
        }
        appointment.Cancel();
        await appointments.SaveAsync(ct);
        return true;
    }

    public Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default) => appointments.DoctorsAsync(ct);

    public Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default) => appointments.RoomsAsync(ct);
}
