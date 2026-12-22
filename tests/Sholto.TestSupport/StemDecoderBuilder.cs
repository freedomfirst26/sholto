using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio;

namespace Sholto.TestSupport;

internal sealed class StemDecoderBuilder
{
    public StemDecoder Build(IAudioFileDecoder decoder) =>
        new(decoder, new PoolBackgroundWork(), new SampleBufferPool(Options.Create(new SampleBufferPoolOptions())));
}
