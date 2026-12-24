namespace Sholto.App.Audio.Output;

/// <summary>Recognises the built-in sound card of whichever DJ controller(s) are
/// supported, by name fragments supplied by the controller mappings: one list per
/// controller, the most preferred controller first. Used to tell
/// the controller's playback device / PipeWire sink apart from ordinary speakers.</summary>
public sealed class ControllerSoundCard(IReadOnlyList<IReadOnlyList<string>> nameFragments) : IControllerSoundCard
{
    private readonly IReadOnlyList<IReadOnlyList<string>> _nameFragments = nameFragments;

    /// <summary>True if the node/description name contains any fragment
    /// (case-insensitive). False for null/empty.</summary>
    public bool Matches(string? nodeOrDesc) => Rank(nodeOrDesc) != int.MaxValue;

    public int Rank(string? nodeOrDesc)
    {
        if (string.IsNullOrEmpty(nodeOrDesc)) return int.MaxValue;
        for (var controller = 0; controller < _nameFragments.Count; controller++)
            foreach (var fragment in _nameFragments[controller])
                if (!string.IsNullOrEmpty(fragment) && nodeOrDesc.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                    return controller;
        return int.MaxValue;
    }
}
