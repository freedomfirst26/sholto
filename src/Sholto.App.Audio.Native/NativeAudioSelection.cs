namespace Sholto.App.Audio.Native;

/// <summary>What came of asking for the sound engine: its parts, or null when it cannot be used (the reason is in the
/// log).</summary>
public sealed record NativeAudioSelection(NativeAudio? Audio);
