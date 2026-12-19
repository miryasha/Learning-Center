namespace ClinicSuite.Shared.UI.Messages;

/// <summary>
/// "Something happened" news for the Shell's status bar, sent with WeakReferenceMessenger (module 07): the module that
/// sends it does not know who listens, and the Shell does not know which module sent it.
/// </summary>
public sealed record StatusMessage(string Text);
