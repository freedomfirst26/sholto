using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;

namespace Sholto.Interface.Bench.Engines;

/// <summary>Every engine option at its default, as Bench's C# engine is built.</summary>
internal sealed class NativeBenchLibraryFactory
{
    public NativeBenchLibrary Create()
    {
        var timing = Options.Create(new AudioTimingOptions());
        var config = new NativeEngineConfigFactory(
            Options.Create(new GainStagingOptions()), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
            Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
            Options.Create(new PadEffectOptions()), timing, Options.Create(new MixRecordingOptions()));
        return new NativeBenchLibrary(new NativeEngineApi(), config, timing.Value);
    }
}
