namespace ClinicSuite.Domain;

/// <summary>
/// A business rule was broken. The message is written for the person using the app: the API sends it back as the
/// "detail" of a 409 Conflict response, and the desktop shows it as it is.
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }

    public BusinessRuleException() { }

    public BusinessRuleException(string message, Exception innerException) : base(message, innerException) { }
}
