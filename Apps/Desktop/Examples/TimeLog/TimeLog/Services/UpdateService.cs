using System.IO;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Velopack;

namespace TimeLog.Services;

/// <summary>
/// Updates with Velopack: looks in TimeLog:UpdateSource (a web address or a folder made by build/release.ps1) for a newer
/// version, downloads it, and restarts into it. Works only in a copy installed with the Setup.exe that "vpk pack" makes.
/// </summary>
public sealed class UpdateService(IOptions<TimeLogOptions> options, ILogger<UpdateService> logger) : IUpdateService
{
    private UpdateManager? _manager;
    private UpdateInfo? _found;

    public async Task<UpdateCheck> CheckAsync()
    {
        var source = options.Value.UpdateSource;
        if (string.IsNullOrWhiteSpace(source))
            return new UpdateCheck(false, "Updates are not set up: TimeLog:UpdateSource in appsettings.json is empty.");

        _manager ??= new UpdateManager(source);
        if (!_manager.IsInstalled)
            return new UpdateCheck(false, "Updates work only in the installed app (Setup.exe from build\\release.ps1).");

        try
        {
            _found = await _manager.CheckForUpdatesAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Could not check {Source} for updates", source);
            return new UpdateCheck(false, "Could not check for updates. Are you online? The details are in the log.");
        }

        return _found is null
            ? new UpdateCheck(false, $"You have the latest version, {AppVersion.Current}.")
            : new UpdateCheck(true, $"Version {_found.TargetFullRelease.Version} is ready to install.");
    }

    public async Task DownloadAndRestartAsync()
    {
        if (_manager is null || _found is null)
            throw new InvalidOperationException("Call CheckAsync first and install only when it found a new version.");

        logger.LogInformation("Installing version {Version}", _found.TargetFullRelease.Version);
        await _manager.DownloadUpdatesAsync(_found);
        _manager.ApplyUpdatesAndRestart(_found);
    }
}
