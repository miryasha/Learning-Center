using System.Data;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Data;
using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Features.Scheduling;

public sealed class AppointmentsRepository(ClinicDbContext db) : IAppointmentsRepository
{
    public async Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await db.AppointmentRows(a => a.StartUtc < toUtc && a.EndUtc > fromUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default) =>
        await db.AppointmentRows(a => a.PatientId == patientId).ToListAsync(ct);

    public Task<AppointmentDto?> FindAsync(int id, CancellationToken ct = default) =>
        db.AppointmentRows(a => a.Id == id).SingleOrDefaultAsync(ct);

    public Task<Appointment?> GetAsync(int id, CancellationToken ct = default) =>
        db.Appointments.SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> PatientExistsAsync(int patientId, CancellationToken ct = default) =>
        db.Patients.AnyAsync(p => p.Id == patientId, ct);

    public Task<Doctor?> FindDoctorAsync(int id, CancellationToken ct = default) =>
        db.Doctors.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct);

    public Task<Room?> FindRoomAsync(int id, CancellationToken ct = default) =>
        db.Rooms.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);

    public async Task<BookingResult> AddIfFreeAsync(Appointment appointment, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(appointment);

        // Serializable: SQL Server locks the range it read until the commit, so two people booking the same doctor at
        // the same moment cannot both pass the check. (The loser waits, then sees the first booking.)
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        // The query only narrows the candidates; the rule itself (Appointment.Blocks) lives in the Domain.
        var nearby = await db.Appointments
            .Where(a => (a.DoctorId == appointment.DoctorId || a.RoomId == appointment.RoomId)
                        && a.StartUtc < appointment.EndUtc && a.EndUtc > appointment.StartUtc)
            .ToListAsync(ct);
        if (nearby.Exists(a => a.DoctorId == appointment.DoctorId && a.Blocks(appointment.StartUtc, appointment.EndUtc)))
        {
            return BookingResult.DoctorBusy;
        }
        if (nearby.Exists(a => a.RoomId == appointment.RoomId && a.Blocks(appointment.StartUtc, appointment.EndUtc)))
        {
            return BookingResult.RoomBusy;
        }

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return BookingResult.Booked;
    }

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default) =>
        await db.Doctors.AsNoTracking().OrderBy(d => d.Name).Select(d => new DoctorDto(d.Id, d.Name, d.Specialty)).ToListAsync(ct);

    public async Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default) =>
        await db.Rooms.AsNoTracking().OrderBy(r => r.Name).Select(r => new RoomDto(r.Id, r.Name)).ToListAsync(ct);
}
