namespace TimeLog.Services;

/// <summary>What a check for updates found. <see cref="Message"/> is written for the user.</summary>
public sealed record UpdateCheck(bool IsUpdateAvailable, string Message);

/// <summary>Checks for and installs new versions (Velopack). Behind an interface so the screen can be tested without it.</summary>
public interface IUpdateService
{
    /// <summary>Looks for a newer version. Never throws for the expected cases: not installed, not set up, offline.</summary>
    Task<UpdateCheck> CheckAsync();

    /// <summary>Downloads the version the last check found, closes the app, installs it and starts it again.</summary>
    Task DownloadAndRestartAsync();
}
