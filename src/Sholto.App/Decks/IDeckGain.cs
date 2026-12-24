namespace Sholto.App.Decks;

/// <summary>A deck's output volume: channel fader x crossfade gain x automation gain, applied to the deck's mixer.</summary>
public interface IDeckGain
{
    /// <summary>Raised with <see cref="DeckChange.Volume"/> whenever the mixer volume is applied and
    /// <see cref="DeckChange.ChannelGain"/> when the channel fader changes.</summary>
    event Action<DeckChange>? Changed;

    /// <summary>Channel fader 0..1, or null until measured. Unmeasured plays at unity.</summary>
    double? ChannelGain { get; set; }

    /// <summary>False until the channel fader has been measured.</summary>
    bool GainKnown { get; }

    /// <summary>Channel x crossfade gain, 0 when unmeasured.</summary>
    double EffectiveGain { get; }

    /// <summary>Channel x crossfade gain with an unmeasured fader at unity: what the DJ's mix really lets through.</summary>
    double MixGain { get; }

    /// <summary>Measured and effectively silent.</summary>
    bool IsMuted { get; }

    /// <summary>Set when the crossfader moves.</summary>
    void SetCrossfadeGain(float gain);

    /// <summary>Automation gain 0..1 (default 1), multiplied into the mixer volume after the DJ's channel x
    /// crossfade gain. Automation only takes sound away and never writes the DJ's own values:
    /// <see cref="ChannelGain"/>, <see cref="EffectiveGain"/> and <see cref="IsMuted"/> keep describing the DJ's
    /// mix, and setting it raises no <see cref="Changed"/>.</summary>
    double AutomationGain { get; set; }
}
