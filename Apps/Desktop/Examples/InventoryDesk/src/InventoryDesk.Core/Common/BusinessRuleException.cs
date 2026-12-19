namespace InventoryDesk.Core.Common;

/// <summary>
/// A business rule was broken. The message is written for the user and is safe to show on screen.
/// Services throw it; ViewModels catch it and show <see cref="Exception.Message"/>. Anything else is a bug and is logged.
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }

    public BusinessRuleException() { }

    public BusinessRuleException(string message, Exception innerException) : base(message, innerException) { }
}
