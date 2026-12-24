using Sholto.App.Audio.Tests.Signals;

namespace Sholto.App.Audio.Tests;

/// <summary>v1.5.0 closed on the first pause of a sped-up deck on AVX-512 processors: the varispeed read was compiled by
/// the live audio thread, which treats denormals as zero, and the JIT mistook a denormal-looking constant for zero. So
/// the read must sound the same when that thread is the one that compiles it. Without AVX-512 this passes either way.</summary>
public class VarispeedAudioThreadModeTests
{
    private readonly DenormalsAsZeroThread _audioThread = new();

    [Theory]
    [InlineData(1.024f, 1.024f)]
    [InlineData(1.06f, 0f)]       // the brake of a pause
    [InlineData(1f, 3f)]
    [InlineData(0.9f, 0.9f)]
    public void The_read_sounds_the_same_when_the_audio_thread_compiles_it(float from, float to)
    {
        Assert.SkipUnless(_audioThread.IsSupported, "needs 64-bit x86 Linux");
        var expected = new VarispeedRead().Render(from, to);
        var context = new FreshCodeContext();
        var fresh = context.Create<VarispeedRead>();
        float[] actual = [];

        _audioThread.Run(() => actual = (float[])fresh.GetType().GetMethod(nameof(VarispeedRead.Render))!.Invoke(fresh, [from, to])!);
        context.Unload();

        Assert.NotSame(typeof(VarispeedRead), fresh.GetType());
        Assert.Contains(expected, s => Math.Abs(s) > 0.5f);
        for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], actual[i], 1e-5f);
    }
}
