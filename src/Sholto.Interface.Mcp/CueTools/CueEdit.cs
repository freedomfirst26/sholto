using Sholto.Data.Mixer;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>What an edit call asks for: a new name, a new colour or both. What it leaves out stays, and an empty name
/// clears the name.</summary>
public sealed class CueEdit
{
    private readonly bool _renames;
    private readonly string? _name;
    private readonly CueColour? _colour;

    /// <exception cref="ToolArgumentException">Neither is given, or one cannot be used.</exception>
    public CueEdit(ToolArguments arguments)
    {
        _renames = arguments.Has("name");
        _name = arguments.CueNameOrNull();
        _colour = arguments.CueColourOrNull();
        if (!_renames && _colour is null) throw new ToolArgumentException("give a name, a colour or both");
    }

    /// <summary>The cue's name after the edit; null for none.</summary>
    public string? NameAfter(string? name) => _renames ? _name : name;

    /// <summary>The cue's colour after the edit.</summary>
    public CueColour ColourAfter(CueColour colour) => _colour ?? colour;
}
