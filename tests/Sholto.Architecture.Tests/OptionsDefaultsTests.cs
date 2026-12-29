namespace Sholto.Architecture.Tests;

/// <summary>Pins the default of every option in <c>options-defaults.txt</c>, so a changed default is a decision and shows in
/// the diff. A new options class needs no test of its own for this. Two sets are left out: Sholto.Host's own four, because
/// this project does not reference it, and the controllers' MIDI numbers, which are the makers' facts and not choices.</summary>
public sealed class OptionsDefaultsTests
{
    private const string PinnedFile = "options-defaults.txt";

    private readonly AssemblyReferences _assemblies = new();
    private readonly OptionsDefaults _defaults = new();
    private readonly SourceFiles _sources = new();

    [Fact]
    public void Every_default_is_the_pinned_one()
    {
        var pinned = File.ReadAllLines(Path.Combine(_sources.RepoRoot(), "tests", "Sholto.Architecture.Tests", PinnedFile))
            .Where(line => line.Length > 0 && line[0] != '#').ToList();

        var choices = _assemblies.Production().Where(assembly => assembly.GetName().Name != "Sholto.Interface.Controller.Mappings");

        var problem = Problem(pinned, _defaults.Of(choices.SelectMany(_assemblies.TypesOf)));

        Assert.True(problem is null, problem);
    }

    [Fact]
    public void Planted_changes_are_named()
    {
        var now = _defaults.Of([typeof(PlantedOptions)]);
        Assert.Equal(
            [
                "Sholto.Architecture.Tests.PlantedOptions.Beats = [0.5, 4]",
                "Sholto.Architecture.Tests.PlantedOptions.Hold = 00:00:01.5000000",
                "Sholto.Architecture.Tests.PlantedOptions.Name = \"deck\"",
            ], now);

        Assert.Null(Problem(now, now));
        var problem = Problem([now[0], now[1].Replace("01.5", "02.5"), "Gone.Options.X = 1"], now);
        Assert.NotNull(problem);
        Assert.Contains("- Sholto.Architecture.Tests.PlantedOptions.Hold = 00:00:02.5000000", problem);
        Assert.Contains("- Gone.Options.X = 1", problem);
        Assert.Contains("+ Sholto.Architecture.Tests.PlantedOptions.Hold = 00:00:01.5000000", problem);
        Assert.Contains("+ Sholto.Architecture.Tests.PlantedOptions.Name = \"deck\"", problem);
        Assert.DoesNotContain("PlantedOptions.Beats", problem);
    }

    private static string? Problem(IReadOnlyCollection<string> pinned, IReadOnlyCollection<string> now)
    {
        var changes = pinned.Except(now, StringComparer.Ordinal).Select(line => "- " + line)
            .Concat(now.Except(pinned, StringComparer.Ordinal).Select(line => "+ " + line)).ToList();
        return changes.Count == 0
            ? null
            : $"The defaults differ from tests/Sholto.Architecture.Tests/{PinnedFile}.\n"
              + "Fix: if you meant to change or add a default, take out the lines marked - and put in the ones marked + (sorted). If not, put the old value back in the code.\n"
              + string.Join("\n", changes);
    }
}
