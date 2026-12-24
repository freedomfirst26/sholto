using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Builds sets of two analysed songs with one join: 184 bars at 125 BPM, outro at 152, into 192 bars at 126 BPM
/// with a 32-bar intro.</summary>
internal sealed class JoinSet
{
    public JoinSet()
    {
        From = Song("Glass Harbour", 125, 184, 152, 16);
        To = Song("Night Ferry", 126, 192, 160, 32);
    }

    public SongProfile From { get; }

    public SongProfile To { get; }

    /// <summary>16 bars, every stem stays.</summary>
    public TransitionSettings Sixteen { get; } = new(TransitionLength.Sixteen, TransitionStemMove.Switch,
        new TransitionDeckSettings(true, true, true), new TransitionDeckSettings(true, true, true));

    public SetListDetail Ready() => With(new SetJoin(Guid.Empty, Guid.Empty, JoinState.Ready) { FromBar = 152, ToBar = 16, LengthBars = 16, Settings = Sixteen, Note = "keep" });

    public SetListDetail Unplanned() => With(new SetJoin(Guid.Empty, Guid.Empty, JoinState.Unplanned));

    public SetListDetail With(SetJoin join, SongProfile? from = null, SongProfile? to = null)
    {
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();
        return new SetListDetail(Guid.NewGuid(), "Harbour Friday", 1, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc),
            [new SetSong(first, from ?? From, join with { FromEntryId = first, ToEntryId = second }), new SetSong(second, to ?? To, null)], 600, 0);
    }

    private SongProfile Song(string title, double bpm, int bars, int outro, int intro) => new(Guid.NewGuid(), SongProfileState.Ready)
    {
        Title = title, Bpm = bpm, BarPeriodSec = 240 / bpm, TotalBars = bars, DurationSec = bars * 240 / bpm, PhraseGrid = new DeckPhraseGrid(0, 8),
        Key = new KeyRef(4, false),
        Sections =
        [
            new SongProfileSection(DeckSectionKind.Intro, 0, intro, 5), new SongProfileSection(DeckSectionKind.Drop, intro, outro - intro, 10),
            new SongProfileSection(DeckSectionKind.Outro, outro, bars - outro, 5),
        ],
    };
}
