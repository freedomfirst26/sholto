using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library.Import;
using Sholto.Data;

namespace Sholto.App.Library.Rekordbox;

/// <inheritdoc cref="ITrackImportFactory"/>
/// <remarks>A mark with no colour, or a grey one, takes the same default colour a cue set in Sholto would.</remarks>
public sealed class TrackImportFactory(
    IRekordboxCueColours colours,
    IImportedGridFactory grids,
    IOptions<HotCueOptions> hotCueOptions,
    IOptions<MemoryCueOptions> memoryCueOptions) : ITrackImportFactory
{
    private const int MemoryNum = -1;
    private const int FirstPad = 0;
    private const int LastPad = 7;

    private readonly IRekordboxCueColours _colours = colours;
    private readonly IImportedGridFactory _grids = grids;
    private readonly CueColour _hotCueColour = hotCueOptions.Value.DefaultColour;
    private readonly CueColour _memoryCueColour = memoryCueOptions.Value.DefaultCueColour;
    private readonly CueColour _savedLoopColour = memoryCueOptions.Value.DefaultLoopColour;

    public TrackImport Create(RekordboxTrack track, Guid trackId)
    {
        var hotCues = new List<HotCue>();
        var points = new List<ImportedPoint>();
        double? cuePoint = null;

        foreach (var mark in track.Marks)
        {
            switch (mark.Type)
            {
                case RekordboxMarkType.Load:
                    cuePoint ??= mark.StartSec;
                    break;
                case RekordboxMarkType.Cue or RekordboxMarkType.Loop when mark.Num is >= FirstPad and <= LastPad:
                    hotCues.Add(new HotCue(mark.Num, mark.StartSec, ColourOf(mark) ?? _hotCueColour,
                        string.IsNullOrWhiteSpace(mark.Name) ? null : mark.Name));
                    break;
                case RekordboxMarkType.Cue when mark.Num == MemoryNum:
                    points.Add(new ImportedPoint(mark.StartSec, null, ColourOf(mark) ?? _memoryCueColour, mark.Name));
                    break;
                case RekordboxMarkType.Loop when mark.Num == MemoryNum && mark.EndSec is { } end && end > mark.StartSec:
                    points.Add(new ImportedPoint(mark.StartSec, end, ColourOf(mark) ?? _savedLoopColour, mark.Name));
                    break;
            }
        }

        var grid = _grids.Create(track.Tempos);
        return new TrackImport(trackId, hotCues, points, cuePoint, grid?.Bpm, grid?.DownbeatSec);
    }

    private CueColour? ColourOf(RekordboxMark mark) => mark.Colour is { } rgb ? _colours.Nearest(rgb) : null;
}
