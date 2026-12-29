namespace Sholto.Interface.Bench.Soak;

/// <summary>What an engine under soak is asked to be.</summary>
/// <param name="Decks">How many decks play.</param>
/// <param name="Channels">Output channels: 4 is master and headphone cue.</param>
/// <param name="FramesPerBlock">Frames each render call asks for.</param>
public sealed record SoakShape(int Decks, int Channels, int FramesPerBlock);
