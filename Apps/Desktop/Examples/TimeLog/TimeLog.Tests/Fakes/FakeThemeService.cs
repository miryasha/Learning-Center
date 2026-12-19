using TimeLog.Services;

namespace TimeLog.Tests.Fakes;

/// <summary>Remembers the themes applied, instead of changing WPF resources.</summary>
public sealed class FakeThemeService : IThemeService
{
    public List<string> Applied { get; } = [];

    public void Apply(string theme) => Applied.Add(theme);
}
