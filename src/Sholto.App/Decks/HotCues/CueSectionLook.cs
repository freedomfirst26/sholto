using Sholto.Data;

namespace Sholto.App.Decks.HotCues;

/// <summary>What a hot cue looks like for the section it sits in: its colour and automatic name ("DROP 2").</summary>
public readonly record struct CueSectionLook(CueColour Colour, string Name);
