using ClinicSuite.Domain;
using ClinicSuite.Domain.Scheduling;

namespace ClinicSuite.Domain.Tests;

public class AppointmentTests
{
    private static readonly DateTime Nine = new(2026, 12, 21, 9, 0, 0, DateTimeKind.Utc);

    private static Appointment Book(DateTime start, int minutes) => Appointment.Book(1, 1, 1, start, start.AddMinutes(minutes), "Check-up");

    [Fact]
    public void A_new_appointment_is_booked()
    {
        Assert.Equal(AppointmentStatus.Booked, Book(Nine, 30).Status);
    }

    [Fact]
    public void An_appointment_must_end_after_it_starts()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => Appointment.Book(1, 1, 1, Nine, Nine, ""));

        Assert.Equal("An appointment must end after it starts.", ex.Message);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(241)]
    public void An_appointment_lasts_5_to_240_minutes(int minutes)
    {
        Assert.Throws<BusinessRuleException>(() => Book(Nine, minutes));
    }

    [Fact]
    public void Times_must_be_utc()
    {
        var local = DateTime.SpecifyKind(Nine, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => Appointment.Book(1, 1, 1, local, local.AddMinutes(30), ""));
    }

    [Theory]
    [InlineData(9, 15, true)]    // starts inside
    [InlineData(8, 45, true)]    // ends inside
    [InlineData(9, 30, false)]   // starts when the other ends: back to back is fine
    [InlineData(8, 30, false)]   // ends when the other starts
    public void Blocks_only_overlapping_times(int hour, int minute, bool blocks)
    {
        var booked = Book(Nine, 30);
        var start = new DateTime(2026, 12, 21, hour, minute, 0, DateTimeKind.Utc);

        Assert.Equal(blocks, booked.Blocks(start, start.AddMinutes(30)));
    }

    [Fact]
    public void A_cancelled_appointment_blocks_nothing()
    {
        var booked = Book(Nine, 30);
        booked.Cancel();

        Assert.False(booked.Blocks(Nine, Nine.AddMinutes(30)));
    }

    [Fact]
    public void Only_a_booked_appointment_can_be_completed()
    {
        var booked = Book(Nine, 30);
        booked.Complete();

        Assert.Equal(AppointmentStatus.Completed, booked.Status);
        Assert.Throws<BusinessRuleException>(booked.Complete);
    }

    [Fact]
    public void A_completed_appointment_cannot_be_cancelled()
    {
        var booked = Book(Nine, 30);
        booked.Complete();

        Assert.Throws<BusinessRuleException>(booked.Cancel);
    }
}
