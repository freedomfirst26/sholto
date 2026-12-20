namespace Sholto.App.Audio.BeatFx;

/// <summary>One effect the Beat FX unit can select: its <see cref="Id"/>, the <see cref="Name"/> a DJ reads, and the range
/// and default of its length in beats (echo delay, reverb decay or LFO period).</summary>
public sealed record BeatFxEntry(string Id, string Name, double MinBeats, double MaxBeats, double DefaultBeats);
