using CommunityToolkit.Mvvm.Input;

namespace ClinicSuite.Shell;

/// <summary>One menu button, built from a module's Title and StartRoute.</summary>
public sealed record MenuItemViewModel(string Title, IAsyncRelayCommand OpenCommand)
{
    public string AutomationId => "Menu" + Title;
}
