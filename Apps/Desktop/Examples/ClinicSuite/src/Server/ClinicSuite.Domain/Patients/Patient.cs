namespace ClinicSuite.Domain.Patients;

/// <summary>A person registered at the clinic.</summary>
public sealed class Patient
{
    public const int NameMaxLength = 100;
    public const int PhoneMaxLength = 30;
    private const int OldestAgeInYears = 130;

    private Patient() { } // for EF Core

    public int Id { get; private set; }
    public string FirstName { get; private set; } = "";
    public string LastName { get; private set; } = "";
    public DateOnly DateOfBirth { get; private set; }
    public string Phone { get; private set; } = "";

    /// <summary>Changes on every update (SQL Server rowversion). Two people editing the same patient cannot overwrite each other.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public string FullName => $"{FirstName} {LastName}";

    public static Patient Register(string firstName, string lastName, DateOnly dateOfBirth, string phone, DateOnly today)
    {
        var patient = new Patient
        {
            FirstName = RequiredName(firstName, "first name"),
            LastName = RequiredName(lastName, "last name"),
            DateOfBirth = ValidBirthDate(dateOfBirth, today),
        };
        patient.ChangePhone(phone);
        return patient;
    }

    public void ChangePhone(string phone)
    {
        var trimmed = (phone ?? "").Trim();
        if (trimmed.Length > PhoneMaxLength)
        {
            throw new BusinessRuleException($"A phone number can have at most {PhoneMaxLength} characters.");
        }
        Phone = trimmed;
    }

    private static string RequiredName(string value, string what)
    {
        var trimmed = (value ?? "").Trim();
        if (trimmed.Length == 0)
        {
            throw new BusinessRuleException($"Enter the patient's {what}.");
        }
        if (trimmed.Length > NameMaxLength)
        {
            throw new BusinessRuleException($"The {what} can have at most {NameMaxLength} characters.");
        }
        return trimmed;
    }

    private static DateOnly ValidBirthDate(DateOnly dateOfBirth, DateOnly today)
    {
        if (dateOfBirth > today)
        {
            throw new BusinessRuleException("The date of birth cannot be in the future.");
        }
        if (dateOfBirth < today.AddYears(-OldestAgeInYears))
        {
            throw new BusinessRuleException("Check the date of birth: that is more than 130 years ago.");
        }
        return dateOfBirth;
    }
}
