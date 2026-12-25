namespace Sholto.App.Audio.Native;

/// <summary>What came of asking for the native engine: the engine's parts, or, when it cannot be used, what to tell
/// the DJ (the reason is in the log).</summary>
public sealed record NativeAudioSelection(NativeAudio? Audio, string? Refusal);
