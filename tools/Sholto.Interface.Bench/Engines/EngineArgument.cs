using Sholto.App.Audio.Output;

namespace Sholto.Interface.Bench.Engines;

/// <summary>Reads <c>--engine managed|native</c> out of a command's arguments; managed when it is not there.</summary>
public sealed class EngineArgument
{
    private const string Name = "--engine";

    public AudioEngineKind Read(IReadOnlyList<string> args)
    {
        var kind = AudioEngineKind.Managed;
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] != Name) continue;
            string value = i + 1 < args.Count ? args[++i] : "";
            kind = value switch
            {
                "managed" => AudioEngineKind.Managed,
                "native" => AudioEngineKind.Native,
                _ => throw new ArgumentException($"{Name} takes managed or native, not '{value}'"),
            };
        }
        return kind;
    }
}
