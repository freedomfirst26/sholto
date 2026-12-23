namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>A named hot cue's tab text, worked out once per name.</summary>
/// <param name="Name">The cue's name it was made from.</param>
/// <param name="Label">What the tab shows: "number name", shortened to fit.</param>
/// <param name="TextWidth">The label's width in logical pixels.</param>
internal sealed record HotCueTabLabel(string Name, string Label, float TextWidth);
