using ClinicSuite.Domain;
using ClinicSuite.Domain.Patients;

namespace ClinicSuite.Domain.Tests;

public class PatientTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);

    [Fact]
    public void Register_trims_the_names_and_phone()
    {
        var patient = Patient.Register("  Ana ", " Lopez ", new DateOnly(1990, 4, 12), " 555-0100 ", Today);

        Assert.Equal("Ana Lopez", patient.FullName);
        Assert.Equal("555-0100", patient.Phone);
    }

    [Theory]
    [InlineData("", "Lopez", "Enter the patient's first name.")]
    [InlineData("Ana", "  ", "Enter the patient's last name.")]
    public void A_name_is_required(string first, string last, string message)
    {
        var ex = Assert.Throws<BusinessRuleException>(() => Patient.Register(first, last, new DateOnly(1990, 4, 12), "", Today));

        Assert.Equal(message, ex.Message);
    }

    [Fact]
    public void The_date_of_birth_cannot_be_in_the_future()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => Patient.Register("Ana", "Lopez", Today.AddDays(1), "", Today));

        Assert.Contains("future", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_date_of_birth_more_than_130_years_ago_is_refused()
    {
        Assert.Throws<BusinessRuleException>(() => Patient.Register("Ana", "Lopez", Today.AddYears(-131), "", Today));
    }

    [Fact]
    public void A_phone_number_longer_than_30_characters_is_refused()
    {
        var patient = Patient.Register("Ana", "Lopez", new DateOnly(1990, 4, 12), "", Today);

        Assert.Throws<BusinessRuleException>(() => patient.ChangePhone(new string('5', 31)));
    }
}
