using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>The C# engine: SoundFlow-backed playbacks pulled by the real <see cref="CueOutputRouter"/>.</summary>
internal sealed class ManagedScriptRig(SfEngine engine, IReadOnlyList<IDeckPlayback> decks, CueOutputRouter router) : IScriptRig
{
    private readonly SfEngine _engine = engine;
    private readonly IReadOnlyList<IDeckPlayback> _decks = decks;
    private readonly CueOutputRouter _router = router;

    public IDeckPlayback Deck(int index) => _decks[index];

    public void SetMasterCue(bool on) => _router.MasterCueActive = on;

    public void SetHeadphoneMix(HeadphoneMixGains? mix) => _router.HeadphoneMix = mix;

    public void Render(Span<float> interleaved, int channels) => _router.Render(interleaved, channels);

    public void Dispose()
    {
        foreach (var deck in _decks) deck.Dispose();
        _engine.Dispose();
    }
}
