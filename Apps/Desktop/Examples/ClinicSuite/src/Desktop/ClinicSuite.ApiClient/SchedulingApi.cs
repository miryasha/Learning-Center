using System.Globalization;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.ApiClient;

public sealed class SchedulingApi(HttpClient http) : ApiClientBase(http), ISchedulingApi
{
    public async Task<IReadOnlyList<AppointmentDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await GetAsync<List<AppointmentDto>>($"api/appointments?fromUtc={Iso(fromUtc)}&toUtc={Iso(toUtc)}", ct);

    public async Task<IReadOnlyList<AppointmentDto>> ListForPatientAsync(int patientId, CancellationToken ct = default) =>
        await GetAsync<List<AppointmentDto>>($"api/appointments?patientId={patientId}", ct);

    public Task<AppointmentDto> BookAsync(BookAppointmentRequest request, CancellationToken ct = default) =>
        PostAsync<BookAppointmentRequest, AppointmentDto>("api/appointments", request, ct);

    public Task CompleteAsync(int appointmentId, CancellationToken ct = default) =>
        PostAsync($"api/appointments/{appointmentId}/complete", ct);

    public Task CancelAsync(int appointmentId, CancellationToken ct = default) =>
        PostAsync($"api/appointments/{appointmentId}/cancel", ct);

    public async Task<IReadOnlyList<DoctorDto>> DoctorsAsync(CancellationToken ct = default) =>
        await GetAsync<List<DoctorDto>>("api/doctors", ct);

    public async Task<IReadOnlyList<RoomDto>> RoomsAsync(CancellationToken ct = default) =>
        await GetAsync<List<RoomDto>>("api/rooms", ct);

    // ISO 8601 in UTC with a Z, so the server cannot mistake it for its own local time.
    private static string Iso(DateTime utc) =>
        Uri.EscapeDataString(DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture));
}
