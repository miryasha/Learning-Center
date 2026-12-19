using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Scheduling;

namespace ClinicSuite.Api.Tests;

[Collection(ApiTestGroup.Name)]
public class AppointmentsEndpointTests(ClinicApiFactory api)
{
    private async Task<int> NewPatientAsync() => (await api.Patients().CreateAsync(TestData.NewPatient())).Id;

    [Fact]
    public async Task A_booking_comes_back_with_the_names()
    {
        var patient = await NewPatientAsync();

        var booked = await api.Scheduling().BookAsync(TestData.Booking(patient, TestData.NewDay()));

        Assert.Equal("Dr. Amara Okafor", booked.DoctorName);
        Assert.Equal("Room 1", booked.RoomName);
        Assert.Equal(AppointmentStatus.Booked, booked.Status);
        Assert.Equal(DateTimeKind.Utc, booked.StartUtc.Kind);
    }

    [Fact]
    public async Task A_doctor_cannot_be_double_booked()
    {
        var scheduling = api.Scheduling();
        var nine = TestData.NewDay();
        await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine, room: TestData.Room1));
        var second = await NewPatientAsync();

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            scheduling.BookAsync(TestData.Booking(second, nine.AddMinutes(15), room: TestData.Room2)));

        Assert.True(ex.IsRuleBroken);
        Assert.Equal("Dr. Amara Okafor already has an appointment at that time. Choose another time or another doctor.", ex.Message);
    }

    [Fact]
    public async Task A_room_cannot_be_double_booked()
    {
        var scheduling = api.Scheduling();
        var nine = TestData.NewDay();
        await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine, doctor: TestData.Okafor));
        var second = await NewPatientAsync();

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            scheduling.BookAsync(TestData.Booking(second, nine, doctor: TestData.Weber)));

        Assert.Equal("Room 1 is already booked at that time. Choose another room or another time.", ex.Message);
    }

    [Fact]
    public async Task Back_to_back_appointments_are_fine()
    {
        var scheduling = api.Scheduling();
        var nine = TestData.NewDay();
        await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine));

        var next = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine.AddMinutes(30)));

        Assert.Equal(AppointmentStatus.Booked, next.Status);
    }

    [Fact]
    public async Task Cancelling_frees_the_doctor_and_the_room()
    {
        var scheduling = api.Scheduling();
        var nine = TestData.NewDay();
        var first = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine));
        await scheduling.CancelAsync(first.Id);

        var second = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine));

        Assert.Equal(AppointmentStatus.Booked, second.Status);
    }

    [Fact]
    public async Task The_calendar_lists_only_the_asked_day_in_time_order()
    {
        var scheduling = api.Scheduling();
        var nine = TestData.NewDay();
        var later = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine.AddHours(2)));
        var earlier = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine));
        await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), nine.AddDays(1)));

        var day = await scheduling.ListAsync(nine.Date, nine.Date.AddDays(1));

        Assert.Equal([earlier.Id, later.Id], day.Select(a => a.Id));
    }

    [Fact]
    public async Task A_patients_history_lists_their_appointments()
    {
        var scheduling = api.Scheduling();
        var patient = await NewPatientAsync();
        var booked = await scheduling.BookAsync(TestData.Booking(patient, TestData.NewDay()));

        var history = await scheduling.ListForPatientAsync(patient);

        Assert.Equal([booked.Id], history.Select(a => a.Id));
    }

    [Fact]
    public async Task Completing_twice_is_refused()
    {
        var scheduling = api.Scheduling();
        var booked = await scheduling.BookAsync(TestData.Booking(await NewPatientAsync(), TestData.NewDay()));
        await scheduling.CompleteAsync(booked.Id);

        var ex = await Assert.ThrowsAsync<ApiException>(() => scheduling.CompleteAsync(booked.Id));

        Assert.Contains("Only a booked appointment can be completed", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Booking_an_unknown_patient_is_refused()
    {
        var ex = await Assert.ThrowsAsync<ApiException>(() => api.Scheduling().BookAsync(TestData.Booking(999_999, TestData.NewDay())));

        Assert.Equal("Choose a patient who is registered.", ex.Message);
    }

    [Fact]
    public async Task Doctors_and_rooms_come_from_the_seed_data()
    {
        var scheduling = api.Scheduling();

        Assert.Equal(3, (await scheduling.DoctorsAsync()).Count);
        Assert.Equal(["Room 1", "Room 2", "Room 3"], (await scheduling.RoomsAsync()).Select(r => r.Name));
    }
}
