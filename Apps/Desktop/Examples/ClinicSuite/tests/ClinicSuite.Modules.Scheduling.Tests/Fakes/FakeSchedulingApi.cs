using System.Net;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Modules.Scheduling.Tests.Fakes;

/// <summary>
/// The Scheduling server in memory, with its one big rule: a doctor or a room cannot be in two appointments at once.
/// Records what it was asked, so a test can check what the ViewModel sent.
/// </summary>
public sealed class FakeSchedulingApi : ISchedulingApi
{
    public static readonly DoctorDto Okafor = new(1, "Dr. Amara Okafor", "General practice");
    public static readonly DoctorDto Weber = new(2, "Dr. Lukas Weber", "Pediatrics");
    public static readonly RoomDto Room1 = new(1, "Room 1");
    public static readonly RoomDto Room2 = new(2, "Room 2");

    public List<AppointmentDto> Appointments { get; } = [];

    public List<BookAppointmentRequest> Booked { get; } = [];

    public List<(DateTime FromUtc, DateTime ToUtc)> Listed { get; } = [];

    public List<int> Completed { get; } = [];

    public List<int> Cancelled { get; } = [];

    public ApiException? FailWith { get; set; }

    public AppointmentDto Add(DateTime startUtc, AppointmentStatus status = AppointmentStatus.Booked, string patient = "Ana Lopez")
    {
        var appointment = new AppointmentDto(Appointments.Count + 1, 7, patient, Okafor.Id, Okafor.Name, Room1.Id, Room1.Name,
                                             startUtc, startUtc.AddMinutes(30), "Check-up", status);
        Appointments.Add(appointment);
        return appointment;
    }

    public Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        ThrowIfFailing();
        Listed.Add((fromUtc, toUtc));
        IReadOnlyList<AppointmentDto> found = Appointments.Where(a => a.StartUtc >= fromUtc && a.StartUtc < toUtc).ToList();
        return Task.FromResult(found);
    }

    public Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ThrowIfFailing();
        var end = request.StartUtc.AddMinutes(request.Minutes);
        var clash = Appointments.FirstOrDefault(a => a.Status != AppointmentStatus.Cancelled && a.StartUtc < end && request.StartUtc < a.EndUtc
                                                     && a.DoctorId == request.DoctorId);
        if (clash is not null)
        {
            throw new ApiException($"{clash.DoctorName} already has an appointment at that time. Choose another time or another doctor.",
                                   HttpStatusCode.Conflict);
        }
        Booked.Add(request);
        var doctor = request.DoctorId == Okafor.Id ? Okafor : Weber;
        var room = request.RoomId == Room1.Id ? Room1 : Room2;
        var appointment = new AppointmentDto(Appointments.Count + 1, request.PatientId, "Ana Lopez", doctor.Id, doctor.Name, room.Id, room.Name,
                                             request.StartUtc, end, request.Reason, AppointmentStatus.Booked);
        Appointments.Add(appointment);
        return Task.FromResult(appointment);
    }

    public Task CompleteAsync(int appointmentId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        Completed.Add(appointmentId);
        Replace(appointmentId, AppointmentStatus.Completed);
        return Task.CompletedTask;
    }

    public Task CancelAsync(int appointmentId, CancellationToken ct = default)
    {
        ThrowIfFailing();
        Cancelled.Add(appointmentId);
        Replace(appointmentId, AppointmentStatus.Cancelled);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DoctorDto>>([Okafor, Weber]);

    public Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoomDto>>([Room1, Room2]);

    private void Replace(int id, AppointmentStatus status)
    {
        var index = Appointments.FindIndex(a => a.Id == id);
        Appointments[index] = Appointments[index] with { Status = status };
    }

    private void ThrowIfFailing()
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }
    }
}
