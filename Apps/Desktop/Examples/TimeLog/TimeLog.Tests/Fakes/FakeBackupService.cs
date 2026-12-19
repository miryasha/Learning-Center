using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Remembers where a backup was asked for, instead of copying a database.</summary>
public sealed class FakeBackupService : IBackupService
{
    public List<string> Targets { get; } = [];

    public Task SaveCopyAsAsync(string targetFile)
    {
        Targets.Add(targetFile);
        return Task.CompletedTask;
    }
}
