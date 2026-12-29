using Sholto.Data.Decks;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Glass Harbour from the set lists' worked example: 184 bars at 125, from an intro of 16 to an outro of 32.</summary>
internal sealed class WorkedExampleSong
{
    public const int Bars = 184;

    public SongProfile Create(SongProfileState state = SongProfileState.Ready) => new(Guid.NewGuid(), state)
    {
        Title = "Glass Harbour", Bpm = 125, BarPeriodSec = 1.92, DurationSec = Bars * 1.92, TotalBars = Bars,
        Sections =
        [
            new(DeckSectionKind.Intro, 0, 16, 5), new(DeckSectionKind.Drop, 16, 48, 10), new(DeckSectionKind.Breakdown, 64, 32, 3),
            new(DeckSectionKind.Build, 96, 8, 6), new(DeckSectionKind.Drop, 104, 48, 10), new(DeckSectionKind.Outro, 152, 32, 5),
        ],
    };

    /// <summary>A join of 16 bars, leaving its song on bar 152 and entering the next on <paramref name="toBar"/>.</summary>
    public SetJoin Join(int toBar, JoinState state = JoinState.Ready) =>
        new(Guid.NewGuid(), Guid.NewGuid(), state) { FromBar = 152, ToBar = toBar, LengthBars = 16 };
}
