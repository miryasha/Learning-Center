using System.Net;

namespace ClinicSuite.ApiClient;

/// <summary>
/// The server said no, or could not be reached. <see cref="Exception.Message"/> is written for the user: a broken rule's
/// own text ("Dr. Weber already has an appointment at that time."), or a plain explanation of the problem.
/// </summary>
public sealed class ApiException : Exception
{
    public ApiException() { }

    public ApiException(string message) : base(message) { }

    public ApiException(string message, Exception innerException) : base(message, innerException) { }

    public ApiException(string message, HttpStatusCode? statusCode, Exception? innerException = null)
        : base(message, innerException) => StatusCode = statusCode;

    /// <summary>The HTTP status, or null when the server could not be reached at all.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>409: a business rule refused the change. The message says which.</summary>
    public bool IsRuleBroken => StatusCode == HttpStatusCode.Conflict;
}
