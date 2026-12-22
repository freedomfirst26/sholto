using Sholto.Data.Mixer;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>One mark the memory painter draws, placed on the waveform in logical pixels: <see cref="X"/> is the
/// line (a saved loop's start), <see cref="EndX"/> a saved loop's end (equal to <see cref="X"/> for every other
/// kind). <see cref="Id"/> is the memory point's id, or the hot cue's pad (0-7). <see cref="Label"/> is a memory
/// cue's name (null when unnamed) or a hot cue's number. <see cref="IsActive"/> marks the active saved loop,
/// <see cref="IsRunning"/> the saved loop that is playing as the running loop now.</summary>
public readonly record struct MemoryMark(MemoryMarkKind Kind, int Id, float X, float EndX, CueColour Colour, string? Label, bool IsActive, bool IsRunning);
