using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Host.Tests.SetLists;

/// <summary>One song of a <see cref="SetListLibraryFixture"/>. Its track id ends in <paramref name="Number"/>.</summary>
/// <param name="Analysed">False leaves it with a file and a library row only; the rest is what analysing it will find.</param>
/// <param name="Vocals">True: scanned for vocals, none found. False: never scanned.</param>
internal sealed record FixtureSong(int Number, string Title, double Bpm, string Camelot, bool Analysed, bool Vocals,
    params (SectionKind Kind, int Bars)[] Parts)
{
    public Guid TrackId => Guid.Parse($"aaaaaaaa-0000-0000-0000-{Number:D12}");

    public int Bars => Parts.Sum(part => part.Bars);

    public IReadOnlyList<SongSection> Sections()
    {
        var sections = new List<SongSection>(Parts.Length);
        var start = 0;
        foreach (var (kind, bars) in Parts)
        {
            sections.Add(new SongSection(kind, start, bars));
            start += bars;
        }
        return sections;
    }
}
