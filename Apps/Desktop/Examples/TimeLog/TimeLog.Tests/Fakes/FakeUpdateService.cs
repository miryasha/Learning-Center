using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Says whatever the test sets about updates, and counts installs.</summary>
public sealed class FakeUpdateService : IUpdateService
{
    public UpdateCheck Result { get; set; } = new(false, "You have the latest version, 1.0.0.");

    public int Installs { get; private set; }

    public Task<UpdateCheck> CheckAsync() => Task.FromResult(Result);

    public Task DownloadAndRestartAsync()
    {
        Installs++;
        return Task.CompletedTask;
    }
}
