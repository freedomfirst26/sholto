namespace Sholto.App.Audio.Output;

/// <summary>Recognises the DJ controller's built-in sound card by name, to tell its
/// playback device / PipeWire sink apart from ordinary speakers.</summary>
public interface IControllerSoundCard
{
    /// <summary>True if the node/description name matches the controller's card.
    /// False for null/empty.</summary>
    bool Matches(string? nodeOrDesc);

    /// <summary>Which supported controller a matching name belongs to: 0 is the most preferred. With two controllers
    /// plugged in, everything that needs "the" controller's card takes the lowest, so that the opened device and the
    /// linked PipeWire sink are the same card. <see cref="int.MaxValue"/> when the name does not match.</summary>
    int Rank(string? nodeOrDesc) => Matches(nodeOrDesc) ? 0 : int.MaxValue;
}
