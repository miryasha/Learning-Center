namespace ClinicSuite.Api.Common;

/// <summary>Who is calling. Services ask for this instead of reading HttpContext, so tests can fake it.</summary>
public interface ICurrentUser
{
    string Name { get; }
}
