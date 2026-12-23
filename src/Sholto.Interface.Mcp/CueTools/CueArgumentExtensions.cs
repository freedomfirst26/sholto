using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Reads the arguments the hot cue and memory cue tools share.</summary>
public static class CueArgumentExtensions
{
    /// <summary>The <c>name</c> field, trimmed; null when it is missing or blank. A name longer than the screen lets the DJ
    /// type is refused.</summary>
    public static string? CueNameOrNull(this ToolArguments arguments)
    {
        var name = arguments.TextOrNull("name");
        return name is null || name.Length <= MemoryPoint.MaxNameLength
            ? name
            : throw new ToolArgumentException($"name must be {MemoryPoint.MaxNameLength} characters or fewer");
    }

    /// <summary>The <c>colour</c> field, or null when it is missing.</summary>
    public static CueColour? CueColourOrNull(this ToolArguments arguments) =>
        arguments.ChoiceOrNull("colour", [.. Enum.GetNames<CueColour>().Select(colour => colour.ToLowerInvariant())]) is { } colour
            ? Enum.Parse<CueColour>(colour, ignoreCase: true)
            : null;

    /// <summary>The <c>id</c> field of a memory cue or saved loop. A point the library has not confirmed yet has one below zero.</summary>
    public static int MemoryPointId(this ToolArguments arguments) => arguments.Whole("id", int.MinValue, int.MaxValue);
}
