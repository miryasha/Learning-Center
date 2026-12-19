using System.Windows;
using TimeLog.Models;

namespace TimeLog.Services;

/// <summary>
/// Swaps the color dictionary (Themes/Light.xaml or Themes/Dark.xaml) in the application resources. Every brush in
/// Themes/Styles.xaml and the Views is a DynamicResource, so the whole window follows at once, without a restart.
/// </summary>
public sealed class ThemeService : IThemeService
{
    public void Apply(string theme)
    {
        var name = theme == UserSettings.DarkTheme ? "Dark" : "Light";
        var colors = new ResourceDictionary { Source = new Uri($"pack://application:,,,/TimeLog;component/Themes/{name}.xaml") };

        // App.xaml merges the colors first and the styles second; replace only the colors.
        var merged = Application.Current.Resources.MergedDictionaries;
        merged[0] = colors;
    }
}
