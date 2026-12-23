using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;

namespace Sholto.TestSupport.Decks;

internal sealed class StemDecoderBuilder
{
    public StemDecoder Build(IAudioFileDecoder decoder) =>
        new(decoder, new PoolBackgroundWork(), new BufferPool<float>(Options.Create(new BufferPoolOptions())),
            new StemSetManifestReader());
}
