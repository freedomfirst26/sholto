using System.Reflection;
using System.Runtime.CompilerServices;

namespace Sholto.Architecture.Tests;

/// <summary>Sholto.Music holds the music rules both sides of the bus use. It is open to every layer because it can carry
/// nothing between them: it references nothing and holds no state. Every type is a class of consts or a read-only
/// struct of plain numbers.</summary>
public sealed class MusicLayerTests
{
    private const string Music = "Sholto.Music";

    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private readonly AssemblyReferences _references = new();

    [Fact]
    public void MusicReferencesNothingButTheRuntime()
    {
        var offending = _references.Of(Music)
            .Where(reference => !_references.IsUnder(reference, "System"))
            .ToList();

        Assert.True(offending.Count == 0, $"{Music} must not reference: {string.Join(", ", offending)}");
    }

    [Fact]
    public void MusicHoldsNoState()
    {
        var types = Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, Music + ".dll")).GetTypes()
            .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false) && !type.Name.StartsWith('<'))
            .ToList();
        Assert.NotEmpty(types);

        var offenders = types
            .Select(type => (type, problem: ProblemWith(type)))
            .Where(hit => hit.problem is not null)
            .Select(hit => $"{hit.type.FullName}: {hit.problem}")
            .ToList();

        Assert.True(offenders.Count == 0, $"{Music} must hold only pure values. Offenders:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void TheStateCheckCatchesState()
    {
        // Guards the check against going vacuous.
        Assert.Equal("neither a const class nor a read-only struct", ProblemWith(typeof(MusicLayerTests)));
        Assert.Equal("neither a const class nor a read-only struct", ProblemWith(typeof(Settable)));
        Assert.Equal("fields that are not plain numbers: Shared", ProblemWith(typeof(HoldsAnArray)));
        Assert.Null(ProblemWith(typeof(Plain)));
    }

    /// <summary>Why <paramref name="type"/> could hold state, or null when it cannot.</summary>
    private string? ProblemWith(Type type)
    {
        bool constClass = type.IsAbstract && type.IsSealed;
        bool readOnlyStruct = type.IsValueType && type.IsDefined(typeof(IsReadOnlyAttribute), inherit: false);
        if (!constClass && !readOnlyStruct) return "neither a const class nor a read-only struct";

        var held = type.GetFields(Declared)
            .Where(field => !field.IsLiteral && (field.IsStatic || !field.FieldType.IsPrimitive))
            .Select(field => field.Name)
            .ToList();
        return held.Count == 0 ? null : "fields that are not plain numbers: " + string.Join(", ", held);
    }

    private struct Settable
    {
        public int Value { get; set; }
    }

    private readonly struct HoldsAnArray(int[] shared)
    {
        public readonly int[] Shared = shared;
    }

    private readonly record struct Plain(double Value);
}
