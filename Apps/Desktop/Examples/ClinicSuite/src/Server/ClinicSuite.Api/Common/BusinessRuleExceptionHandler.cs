using ClinicSuite.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace ClinicSuite.Api.Common;

/// <summary>
/// Turns a broken business rule into "409 Conflict" with a ProblemDetails body (the standard error shape of HTTP APIs,
/// RFC 9457) whose "detail" is the message for the user. Controllers stay free of try/catch.
/// Any other exception stays a 500 with no details, and is logged.
/// </summary>
public sealed class BusinessRuleExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BusinessRuleException rule)
        {
            return false;
        }
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The request breaks a business rule.",
                Detail = rule.Message,
            },
        });
    }
}
