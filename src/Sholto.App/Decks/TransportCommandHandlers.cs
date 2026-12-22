using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.App.Mixer;

namespace Sholto.App.Decks;

/// <summary>Executes the transport commands: play, restart, both CUE buttons, tempo range. Depends only
/// on <see cref="IDecks"/>, <see cref="IPlaybackRequests"/>, <see cref="ICueRouting"/> and <see cref="IDeckCuePoint"/>, so it is testable with a fake deck.</summary>
public sealed class TransportCommandHandlers(IDecks decks, IPlaybackRequests playback, ICueRouting cueRouting, IDeckCuePoint cuePoint) :
    ICommandHandler<TogglePlay>,
    ICommandHandler<PressCue>,
    ICommandHandler<RestartTrack>,
    ICommandHandler<ToggleHeadphoneCue>,
    ICommandHandler<ToggleMasterCue>,
    ICommandHandler<SetHeadphoneMix>,
    ICommandHandler<CycleTempoRange>
{
    private readonly IDecks _decks = decks;
    private readonly IPlaybackRequests _playback = playback;
    private readonly ICueRouting _cueRouting = cueRouting;
    private readonly IDeckCuePoint _cuePoint = cuePoint;

    public void Handle(in TogglePlay command) => _playback.OnPlayPressed(command.Deck);

    public void Handle(in PressCue command) => _cuePoint.Press(command.Deck, command.Pressed);

    public void Handle(in RestartTrack command) => _decks.DeckFor(command.Deck).Transport.SeekToFraction(0);

    public void Handle(in ToggleHeadphoneCue command) => _cueRouting.ToggleHeadphoneCue(command.Deck);

    public void Handle(in ToggleMasterCue command) => _cueRouting.ToggleMasterCue();

    public void Handle(in SetHeadphoneMix command) => _cueRouting.SetHeadphoneMix(command.Position);

    public void Handle(in CycleTempoRange command) => _decks.DeckFor(command.Deck).CycleTempoRange();
}
