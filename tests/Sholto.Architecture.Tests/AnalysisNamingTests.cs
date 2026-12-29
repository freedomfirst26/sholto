using System.Text.RegularExpressions;

namespace Sholto.Architecture.Tests;

/// <summary>In the analysis code a name says how big a thing is: an analyzer computes one result itself, an analysis stage
/// runs several analyzers and tool steps in a fixed order.</summary>
public sealed partial class AnalysisNamingTests
{
    // BatchAnalyzer runs whole tracks through decode, beats and key: a stage by this rule, named before it.
    private readonly ShrinkingBaseline _baseline = new(
        "An analyzer computes one result: it is IXAnalyzer : IAnalyzer with an XAnalyzer class, never in a Stages folder. "
        + "Something that runs several analyzers is an XStage (XAnalysisStage) in Sholto.App.Analysis/Stages.",
        "one result: implement IXAnalyzer and let that extend IAnalyzer. Several steps: name it XAnalysisStage and put it in Stages.",
        "BatchAnalyzer",
        "IBatchAnalyzer");

    private readonly SourceFiles _sources = new();

    [GeneratedRegex(@"^(?:(?:public|internal|sealed|abstract|partial)\s+)*(?<kind>class|interface)\s+(?<name>\w+)(?:<[^>]*>)?(?<rest>[^{]*)", RegexOptions.Multiline)]
    private static partial Regex Declaration();

    [Fact]
    public void Analyzers_and_stages_are_what_their_names_say()
    {
        var found = _sources.All()
            .Select(path => (Path: Path.GetRelativePath(_sources.RepoRoot(), path), Name: Offender(path, File.ReadAllText(path))))
            .Where(hit => hit.Name is not null)
            .Select(hit => (hit.Name!, hit.Path))
            .ToList();

        var problem = _baseline.Problem(found);

        Assert.True(problem is null, problem);
    }

    [Theory]
    [InlineData("Analyzers/Keys/KeyAnalyzer.cs", "public sealed class KeyAnalyzer : IKeyAnalyzer", null)]
    [InlineData("Analyzers/Keys/IKeyAnalyzer.cs", "public interface IKeyAnalyzer : IAnalyzer", null)]
    [InlineData("Analyzers/Waveform/WaveAnalyzer.cs", "public sealed class WaveAnalyzer(\n    IOptions<WaveOptions> options,\n    ILog log) : IWaveAnalyzer", null)]
    [InlineData("Stages/StemAnalysisStage.cs", "public sealed class StemAnalysisStage(ILog log) : IStemStage", null)]
    [InlineData("Analyzers/Keys/KeyAnalyzer.cs", "public sealed class KeyAnalyzer", "KeyAnalyzer")]
    [InlineData("Analyzers/Keys/IKeyAnalyzer.cs", "public interface IKeyAnalyzer", "IKeyAnalyzer")]
    [InlineData("Stages/StemAnalyzer.cs", "public sealed class StemAnalyzer : IStemAnalyzer", "StemAnalyzer")]
    [InlineData("Analyzers/Stems/StemAnalysisStage.cs", "public sealed class StemAnalysisStage : IStemStage", "StemAnalysisStage")]
    [InlineData("Stages/StemPipeline.cs", "public sealed class StemPipeline : IStemStage", "StemPipeline")]
    public void A_planted_wrong_name_is_found(string path, string code, string? offender) =>
        Assert.Equal(offender, Offender("src/Sholto.App.Analysis/" + path, code));

    private string? Offender(string path, string text)
    {
        var type = Declaration().Match(text);
        if (!type.Success) return null;
        var name = type.Groups["name"].Value;
        var bases = type.Groups["rest"].Value;
        var inStages = path.Replace('\\', '/').Contains("/Stages/", StringComparison.Ordinal);

        if (name.EndsWith("Analyzer", StringComparison.Ordinal) && name != "IAnalyzer")
        {
            var expected = type.Groups["kind"].Value == "interface" ? @":\s*IAnalyzer\b" : @"[:,]\s*I\w+Analyzer\b";
            return inStages || !Regex.IsMatch(bases, expected) || name.Contains("Batch", StringComparison.Ordinal) ? name : null;
        }

        var isStage = name.EndsWith("Stage", StringComparison.Ordinal);
        return inStages != (isStage && (inStages || name.EndsWith("AnalysisStage", StringComparison.Ordinal))) ? name : null;
    }
}
