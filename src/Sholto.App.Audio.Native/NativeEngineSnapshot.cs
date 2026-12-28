namespace Sholto.App.Audio.Native;

/// <summary>The engine's state block. <see cref="AppliedSeq"/> (bus and tap orders) is read first.</summary>
internal readonly record struct NativeEngineSnapshot(
    ulong AppliedSeq,
    long OverDeadline,
    long Late,
    long DeadlineMicros,
    long AudioThreadId,
    bool Faulted,
    long TapCapturedFrames,
    long TapDroppedFrames);
