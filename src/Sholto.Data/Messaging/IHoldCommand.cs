namespace Sholto.Data.Messaging;

/// <summary>A command sent at both edges of a control that is held: once when it goes down, once when it is let go. A release
/// always runs, whatever the deck holds and also while the guide is open, so nothing can stay held.</summary>
public interface IHoldCommand : IDeckCommand
{
    /// <summary>True when this is the letting go.</summary>
    bool IsRelease { get; }
}
