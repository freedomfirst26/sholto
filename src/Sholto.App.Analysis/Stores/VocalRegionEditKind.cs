namespace Sholto.App.Analysis.Stores;

/// <summary>What a hand edit does to a track's detected vocal bars.</summary>
public enum VocalRegionEditKind
{
    /// <summary>Remove this span from the bars ("Not vocals").</summary>
    Erase = 0,

    /// <summary>Add this span as a bar (reserved for painting bars by hand).</summary>
    Add = 1,
}
