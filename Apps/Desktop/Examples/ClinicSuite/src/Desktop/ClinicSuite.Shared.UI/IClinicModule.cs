using Microsoft.Extensions.DependencyInjection;

namespace ClinicSuite.Shared.UI;

/// <summary>
/// The contract every module implements. The Shell only knows this interface: it builds its menu from
/// <see cref="Title"/>, merges <see cref="Views"/>, and calls <see cref="Register"/> at startup.
/// A new module is a new class library with one class implementing this, and one line in the Shell.
/// </summary>
public interface IClinicModule
{
    /// <summary>The menu text.</summary>
    string Title { get; }

    /// <summary>The route the menu opens (see <see cref="Navigation.Routes"/>).</summary>
    string StartRoute { get; }

    /// <summary>The module's ResourceDictionary of DataTemplates (ViewModel to View). The Shell merges it.</summary>
    Uri Views { get; }

    /// <summary>Registers the module's ViewModels and its routes.</summary>
    void Register(IServiceCollection services);
}
