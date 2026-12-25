using System.Reflection;

namespace Sholto.Architecture.Tests;

/// <summary>Collaborators arrive through a primary constructor and are kept in fields. The compiler does the third part:
/// CS9124 and CS9107 (a parameter both stored and used directly) are errors in Directory.Build.props.</summary>
public sealed class PrimaryConstructorTests
{
    private readonly SourceFiles _sources = new();
    private readonly AssignOnlyConstructorScanner _scanner = new();
    private readonly AssemblyReferences _assemblies = new();

    [Fact]
    public void A_constructor_that_only_copies_its_parameters_is_a_primary_constructor()
    {
        var offenders = _sources.All()
            .Select(path => (Name: _scanner.Offender(File.ReadAllText(path)), Path: Path.GetRelativePath(_sources.RepoRoot(), path)))
            .Where(hit => hit.Name is not null)
            .Select(hit => $"  {hit.Name} ({hit.Path})")
            .ToList();

        Assert.True(offenders.Count == 0,
            "These constructors only copy parameters into members; use a primary constructor.\n"
            + "Fix: public sealed class Tags(ITagStore store) { private readonly ITagStore _store = store; }\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void Members_use_the_field_not_the_constructor_parameter()
    {
        var offenders = _assemblies.Production().SelectMany(_assemblies.TypesOf).SelectMany(CapturedParameters).ToList();

        Assert.True(offenders.Count == 0,
            "These primary constructor parameters are used directly inside a member, so they can be reassigned and are easy to store twice.\n"
            + "Fix: add private readonly T _name = name; and use _name:\n  " + string.Join("\n  ", offenders));
    }

    [Theory]
    [InlineData("public sealed class Tags\n{\n    private readonly IStore _store;\n    public Tags(IStore store)\n    {\n        _store = store;\n    }\n}", "Tags")]
    [InlineData("public sealed class Tags\n{\n    public Tags(IStore store) { _store = store; }\n}", "Tags")]
    [InlineData("internal sealed class Tags\n{\n    internal Tags(IOptions<TagOptions> options) => _options = options.Value;\n}", "Tags")]
    [InlineData("public sealed class Tags\n{\n    public Tags(IStore store)\n    {\n        _store = store;\n        _store.Open();\n    }\n}", null)]
    [InlineData("public sealed class Tags\n{\n    internal Tags(IStore store)\n    {\n        _store = store;\n    }\n}", null)]
    [InlineData("public sealed class Tags : Labels\n{\n    public Tags(IStore store) : base(store)\n    {\n        _store = store;\n    }\n}", null)]
    [InlineData("public sealed class Tags\n{\n    public Tags(IStore store)\n    {\n        _store = store;\n    }\n    public Tags(string path)\n    {\n        _path = path;\n    }\n}", null)]
    [InlineData("public sealed class Tags(IStore store)\n{\n    private readonly IStore _store = store;\n}", null)]
    public void A_planted_copying_constructor_is_found(string code, string? offender) => Assert.Equal(offender, _scanner.Offender(code));

    [Fact]
    public void A_planted_captured_parameter_is_found()
    {
        Assert.Equal(["Sholto.Architecture.Tests.CapturesItsParameter: size"], CapturedParameters(typeof(CapturesItsParameter)));
        Assert.Empty(CapturedParameters(typeof(ShrinkingBaseline)));
    }

    // The compiler keeps a parameter that a member uses in a field named "<parameter>P". Private nested helpers (a
    // disposable with one line in it) are left alone.
    private IEnumerable<string> CapturedParameters(Type type) =>
        type.IsNestedPrivate
            ? []
            : type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(field => field.Name.StartsWith('<') && field.Name.EndsWith(">P", StringComparison.Ordinal))
                .Select(field => $"{type.FullName}: {field.Name[1..^2]}");
}
