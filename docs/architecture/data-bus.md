# Data bus

Part of the [architecture overview](README.md).

The one in-process bus that every interface and the core talk through. It carries three message kinds: Commands in, Queries in with a typed answer, Events out. It references nothing.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Data`](../../src/Sholto.Data/README.md) | The bus: Commands, Queries, Events, `DataBus`, `IAppThread`, `IFrameClock` and logging contracts. Holds records, enums and interfaces; no logic. |

## Project references

- `Sholto.Data` references nothing.

## Threads and processes

The main process, the UI thread.

- `Sholto.Data`: `DataBus.Send` is synchronous and runs on the caller's thread, which is the UI thread in the app.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** `DataBus.Send` is synchronous: the Command handler runs on the sender's thread (the UI thread) before `Send` returns.
- **Every flow** returns through the bus as Events.

## Commands for a deck

A Command that acts on a deck is an `IDeckCommand` (`int Deck`); one that is held down and let go is also an `IHoldCommand` (`IsRelease`). The core gates the first kind on whether the deck is ready ([Application core](application-core.md#is-the-deck-ready)); a release always runs.

| Event | Kind | Says |
|---|---|---|
| `DeckNotReady` | fact | A Command was refused, and why: empty, loading, load failed, no stems |
| `DeckPlayWaitingChanged` | state | PLAY is kept for the track that is loading, with the blink's phase |

## A deck's mixer channel

Each control on a deck's channel is announced by one state Event, so a late subscriber gets the current value. None of them carries a deck held silent while it runs up to a phrase transition's start, or the cap a transition puts on a stem while it rides it; a transition touches nothing else on the channel.

| Event | Carries | Published by |
|---|---|---|
| `DeckChannelChanged` | EQ low, mid and high, filter, trim (0 to 1, 0.5 neutral) | `DeckChannel` |
| `DeckMixChanged` | Channel fader, and its gain with the crossfader | `DeckEventPublisher` |
| `StemLevelChanged`, `StemMuteChanged` | One stem's level and mute | `DeckStemMix` |
| `CrossfaderChanged` | The crossfader, for both decks | `MixerSession` |

`DeckChannelChanged` holds the values the deck plays with, whoever set them:

- **Start-up:** everything at 0.5, because that is how the deck plays until a control moves. The controller reports a knob only when it moves, so a knob that was left turned shows once it is touched. The same goes for a controller that is plugged in later.
- **Track load:** the EQ and the filter go back to 0.5 as the load begins; trim stays.
- **Emptied deck** (undoing a load onto an empty deck): nothing changes.
- **A repeated value** publishes nothing. There is no throttling: a turned knob publishes each new value it sends, on the UI thread, without allocating. A subscriber that draws should keep the latest and draw on the frame clock.
