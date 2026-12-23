using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Recording;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Output;

/// <summary>Builds the <see cref="CueOutputRouter"/> that is the playback device's
/// single source.</summary>
public interface ICueOutputRouterFactory
{
    /// <param name="masterCueActive">Initial MASTER CUE state, re-applied across device switches.</param>
    /// <param name="masterTap">Handed every finished device buffer; the same one across device switches.</param>
    /// <param name="headphoneMix">Initial headphones MIX knob gains, re-applied across device switches; null until the knob is first turned.</param>
    internal CueOutputRouter Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive, IMasterTap masterTap,
        HeadphoneMixGains? headphoneMix);
}
