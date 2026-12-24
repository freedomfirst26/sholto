namespace Sholto.App.Audio.Output;

/// <summary>Recognises the built-in sound card of whichever DJ controller(s) are
/// supported, by name fragments supplied by the controller mappings: one list per
/// controller, the most preferred controller first. Used to tell
/// the controller's playback device / PipeWire sink apart from ordinary speakers.</summary>
/// <param name="nameFragments">Each controller's name fragments.</param>
/// <param name="modelNames">Each controller's model name, in the same order. A fragment may be the maker's name, which
/// other models' cards carry too: a card that names another controller is that controller's, never this one's.</param>
public sealed class ControllerSoundCard(IReadOnlyList<IReadOnlyList<string>> nameFragments, IReadOnlyList<string>? modelNames = null)
    : IControllerSoundCard
{
    private readonly IReadOnlyList<string> _modelNames = modelNames ?? [];
    private readonly IReadOnlyList<IReadOnlyList<string>> _nameFragments = nameFragments;

    /// <summary>True if the node/description name contains any fragment
    /// (case-insensitive). False for null/empty.</summary>
    public bool Matches(string? nodeOrDesc) => Rank(nodeOrDesc) != int.MaxValue;

    public int Rank(string? nodeOrDesc)
    {
        if (string.IsNullOrEmpty(nodeOrDesc)) return int.MaxValue;
        for (var controller = 0; controller < _nameFragments.Count; controller++)
            foreach (var fragment in _nameFragments[controller])
                if (!string.IsNullOrEmpty(fragment) && nodeOrDesc.Contains(fragment, StringComparison.OrdinalIgnoreCase)
                    && !NamesAnotherController(nodeOrDesc, controller))
                    return controller;
        return int.MaxValue;
    }

    private bool NamesAnotherController(string nodeOrDesc, int controller)
    {
        for (var other = 0; other < _modelNames.Count; other++)
            if (other != controller && nodeOrDesc.Contains(_modelNames[other], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
