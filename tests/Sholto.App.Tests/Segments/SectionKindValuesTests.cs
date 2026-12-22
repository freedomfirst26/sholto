using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Decks;
using Xunit;

namespace Sholto.App.Tests.Segments;

/// <summary>Pins the section kinds' numbers (4 and 5 were Verse and Chorus and stay unused) and that the bus-side twin
/// has the same names and numbers.</summary>
public sealed class SectionKindValuesTests
{
    [Fact]
    public void Kinds_KeepTheirNumbers()
    {
        Assert.Equal([0, 1, 2, 3, 6, 7, 8], Enum.GetValues<SectionKind>().Select(k => (int)k));
        Assert.Equal(6, (int)SectionKind.Bridge);
        Assert.Equal(8, (int)SectionKind.Section);
    }

    [Fact]
    public void TheBusSideKinds_MatchByNameAndNumber() =>
        Assert.Equal(
            Enum.GetValues<SectionKind>().Select(k => (k.ToString(), (int)k)),
            Enum.GetValues<DeckSectionKind>().Select(k => (k.ToString(), (int)k)));
}
