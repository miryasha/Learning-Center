namespace ClinicSuite.Api.Common;

/// <summary>Names of the authorization policies, so controllers and Program.cs cannot disagree on spelling.</summary>
public static class Policies
{
    /// <summary>Signed in, and (outside Development) a member of the clinic staff Windows group.</summary>
    public const string ClinicStaff = "ClinicStaff";
}
