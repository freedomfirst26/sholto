namespace Sholto.App.Audio.Native;

/// <summary>A deck's state block, read with <see cref="AppliedSeq"/> first: once that is at least an order's number the
/// other fields include the order.</summary>
internal readonly record struct NativeDeckSnapshot(ulong AppliedSeq, double Position, bool Playing);
