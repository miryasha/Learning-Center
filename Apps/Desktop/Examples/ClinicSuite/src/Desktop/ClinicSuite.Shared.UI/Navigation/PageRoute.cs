namespace ClinicSuite.Shared.UI.Navigation;

/// <summary>A module registers one of these per screen: the route's name and the ViewModel that shows it.</summary>
public sealed record PageRoute(string Route, Type ViewModelType);
