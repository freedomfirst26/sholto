using SoundFlow.Abstracts;

namespace Sholto.App.Audio.Mixing;

/// <summary>
/// SoundFlow multiplies every component's output by its pan law in <c>SoundComponent.Process</c>: at the centre pan that is
/// Volume x sqrt(0.5), so each component in a chain costs 3 dB. Sholto's chain has four of them (the deck's player, the deck's
/// mixer, the router and the device's master mixer). These set a component's Volume so the factor SoundFlow computes is
/// exactly 1f; its stereo path then skips the multiply and its multichannel path multiplies by 1, so the stage is bit-exact.
/// </summary>
public static class SoundComponentUnityGainExtensions
{
    private const float CentrePan = 0.5f;

    /// <summary>Centre the pan and pick the Volume whose centre-pan factor rounds to exactly 1f.</summary>
    public static void UseUnityGain(this SoundComponent component)
    {
        // SoundFlow's own arithmetic: factor = Volume * MathF.Sqrt(1f - pan). The float that lands on 1f is 1.4142137f,
        // not MathF.Sqrt(2f) (that gives 0.99999994f), so step to it from 1/factor.
        float panFactor = MathF.Sqrt(1f - CentrePan);
        float volume = 1f / panFactor;
        while (volume * panFactor < 1f) volume = MathF.BitIncrement(volume);
        while (volume * panFactor > 1f) volume = MathF.BitDecrement(volume);
        component.Pan = CentrePan;
        component.Volume = volume;
    }
}
