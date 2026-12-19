namespace TimeLog.Services;

/// <summary>Switches the colors of every window between light and dark. Behind an interface: it changes WPF resources.</summary>
public interface IThemeService
{
    /// <summary>Applies <see cref="Models.UserSettings.LightTheme"/> or <see cref="Models.UserSettings.DarkTheme"/>.</summary>
    void Apply(string theme);
}
